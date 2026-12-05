// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services.Transfers;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text.Json;

namespace Lectory.Server.Handlers.Transfers
{
    internal record ProcessQueuedCourseTransfers : IRequest;

    internal class ProcessQueuedCourseTransfersHandler(LectoryDbContext db, IMediator mediator, TransferOriginPolicy policy,
        TransferTickets tickets, CourseTransferClient peer, TransferJobStore store, TransferPublishFiles storage,
        ILogger<ProcessQueuedCourseTransfersHandler> logger) : IRequestHandler<ProcessQueuedCourseTransfers>
    {
        public async Task Handle(ProcessQueuedCourseTransfers request, CancellationToken ct)
        {
            foreach (Guid id in store.Jobs(pendingOnly: true))
            {
                ct.ThrowIfCancellationRequested();
                await using FileStream? lease = store.TryLease(id);
                if (lease is null)
                {
                    continue;
                }

                try
                {
                    if (!store.RemovalRequested(id))
                    {
                        try
                        {
                            await ProcessAsync(id, ct);
                        }
                        catch (OperationCanceledException exception) when (!ct.IsCancellationRequested && store.RemovalRequested(id))
                        {
                            logger.LogDebug(exception, "Course import {ImportId} was stopped", id);
                        }
                    }

                    if (store.RemovalRequested(id))
                    {
                        await DiscardAsync(id, ct);
                    }
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbUpdateException)
                {
                    logger.LogWarning(exception, "Course import {ImportId} will be retried", id);
                }
                finally
                {
                    db.ChangeTracker.Clear();
                }
            }

            store.PruneCompleted();
        }

        private async Task ProcessAsync(Guid id, CancellationToken ct)
        {
            TransferProgress? status = await store.ReadProgressAsync(id, ct);
            if (status?.Phase == TransferPhase.Failed)
            {
                return;
            }
            StopIfRemoving(id);

            TransferJobState? job = await store.ReadJobAsync(id, ct);
            if (job is null)
            {
                return;
            }

            long total = job.Manifest.Assets().Sum(asset => asset.Size);
            if (status?.Phase == TransferPhase.Complete || await IsPublishedAsync(id, ct))
            {
                await CompleteAsync(id, job, total, status?.Phase == TransferPhase.Complete, ct);
                return;
            }

            try
            {
                TransferSource source = await peer.ResolveAsync(Source(job), ct);
                await peer.ClaimAsync(source, ct);
                storage.RecoverUnpublishedVideo(id, job.Manifest);
                await DownloadAsync(id, job.Manifest, source, total, ct);
                StopIfRemoving(id);
                await mediator.Send(new PublishCourseTransfer(id, job.Manifest), ct);
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or HttpRequestException
                or UnauthorizedAccessException or DbUpdateException or CryptographicException or JsonException or TransferSourceException
                || (exception is OperationCanceledException && !ct.IsCancellationRequested && !store.RemovalRequested(id)))
            {
                logger.LogWarning(exception, "Course import {ImportId} failed", id);
                db.ChangeTracker.Clear();
                if (!await IsPublishedAsync(id, ct))
                {
                    TransferProgress? last = await store.ReadProgressAsync(id, ct);
                    TransferFailure failure = TransferFailure.Describe(exception);
                    await store.UpdateAsync(id, new(TransferPhase.Failed, last?.CopiedBytes ?? 0, total, null,
                        job.Manifest.Title, last?.CurrentItem, failure, failure.CanRetry), ct);
                    return;
                }
            }

            await CompleteAsync(id, job, total, false, ct);
        }

        private async Task DiscardAsync(Guid id, CancellationToken ct)
        {
            TransferProgress? status = await store.ReadProgressAsync(id, ct);
            if (status?.Phase != TransferPhase.Complete && !await IsPublishedAsync(id, ct))
            {
                TransferJobState? job = await store.ReadJobAsync(id, ct);
                if (status?.Phase != TransferPhase.Removed)
                {
                    if (job is not null)
                    {
                        storage.ClearUnpublished(id, job.Manifest);
                    }
                    store.ClearParts(id);
                    await store.UpdateAsync(id, new(TransferPhase.Removed, 0, 0, null), ct);
                }

                if (job is not null && !await ReleaseAsync(id, job, ct))
                {
                    return;
                }
                store.ClearDownloads(id);
            }

            store.ClearRemoval(id);
        }

        private async Task<bool> ReleaseAsync(Guid id, TransferJobState job, CancellationToken ct)
        {
            if (!store.AcknowledgementDue(id))
            {
                return false;
            }

            store.RecordAcknowledgementAttempt(id);
            try
            {
                TransferSource source = await peer.ResolveAsync(Source(job), ct);
                await peer.ReleaseAsync(source, ct);
                return true;
            }
            catch (Exception exception) when (exception is HttpRequestException or InvalidDataException
                || (exception is OperationCanceledException && !ct.IsCancellationRequested))
            {
                logger.LogWarning(exception, "Will retry release of the source link for import {ImportId}", id);
                return false;
            }
        }

        private void StopIfRemoving(Guid id)
        {
            if (store.RemovalRequested(id))
            {
                throw new OperationCanceledException("The import is being removed.");
            }
        }

        private Task<bool> IsPublishedAsync(Guid id, CancellationToken ct) => db.Courses.AnyAsync(course => course.Id == id, ct);

        private async Task DownloadAsync(Guid id, TransferManifest manifest, TransferSource source, long total, CancellationToken ct)
        {
            long completed = 0;
            foreach ((TransferAsset asset, string name) in manifest.Items())
            {
                StopIfRemoving(id);
                string path = store.DownloadPath(id, asset);
                long saved = File.Exists(path) ? new FileInfo(path).Length : 0;
                await store.UpdateAsync(id, new(TransferPhase.Copying, completed + saved, total, null, manifest.Title, name), ct);
                for (int attempt = 1; ; attempt++)
                {
                    try
                    {
                        long previous = completed;
                        await peer.DownloadAsync(source, asset, path, (offset, token) =>
                        {
                            StopIfRemoving(id);
                            return store.UpdateAsync(id, new(TransferPhase.Copying, previous + offset, total, null, manifest.Title, name), token);
                        }, ct);
                        break;
                    }
                    catch (Exception exception) when (attempt < 3 && !store.RemovalRequested(id) && Retryable(exception, ct))
                    {
                        logger.LogInformation(exception, "Retrying file {AssetId} for course import {ImportId}", asset.Id, id);
                        await Task.Delay(TimeSpan.FromSeconds(attempt * 2), ct);
                    }
                }

                completed += asset.Size;
            }
        }

        private static bool Retryable(Exception exception, CancellationToken ct) => exception is IOException
            || exception is HttpRequestException { StatusCode: null or >= System.Net.HttpStatusCode.InternalServerError }
            || (exception is OperationCanceledException && !ct.IsCancellationRequested);

        private TransferSource Source(TransferJobState job)
        {
            TransferSource source = policy.ReadLink(tickets.OpenLink(job.ProtectedLink))
                ?? throw new TransferSourceException(TransferFailureKind.InvalidLink, "Invalid course import origin.");
            return source.ForJob(job);
        }

        private async Task CompleteAsync(Guid id, TransferJobState job, long total, bool recorded, CancellationToken ct)
        {
            if (!recorded)
            {
                await store.UpdateAsync(id, new(TransferPhase.Complete, total, total, id, job.Manifest.Title), ct);
                store.ClearParts(id);
            }
            if (!store.AcknowledgementDue(id))
            {
                return;
            }

            store.RecordAcknowledgementAttempt(id);
            try
            {
                await peer.CompleteAsync(await peer.ResolveAsync(Source(job), ct), ct);
            }
            catch (HttpRequestException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound && store.ReceiptExpired(id))
            {
                logger.LogInformation(exception, "Source no longer has the export for import {ImportId}", id);
            }
            catch (Exception exception) when (exception is HttpRequestException or InvalidDataException
                || (exception is OperationCanceledException && !ct.IsCancellationRequested))
            {
                logger.LogWarning(exception, "Will retry completion acknowledgement for import {ImportId}", id);
                return;
            }

            store.ClearDownloads(id);
        }
    }
}
