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
                    await ProcessAsync(id, ct);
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
            TransferJobState? job = await store.ReadJobAsync(id, ct);
            if (job is null)
            {
                return;
            }

            TransferProgress? status = await store.ReadProgressAsync(id, ct);
            if (status?.Phase == TransferPhase.Failed)
            {
                store.ClearDownloads(id);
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
                await mediator.Send(new PublishCourseTransfer(id, job.Manifest), ct);
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or HttpRequestException
                or UnauthorizedAccessException or DbUpdateException or CryptographicException or JsonException
                || (exception is OperationCanceledException && !ct.IsCancellationRequested))
            {
                logger.LogWarning(exception, "Course import {ImportId} failed", id);
                db.ChangeTracker.Clear();
                if (!await IsPublishedAsync(id, ct))
                {
                    storage.ClearUnpublished(id, job.Manifest);
                    TransferProgress? last = await store.ReadProgressAsync(id, ct);
                    await store.UpdateAsync(id, new(TransferPhase.Failed, last?.CopiedBytes ?? 0, total, null,
                        job.Manifest.Title, last?.CurrentItem), ct);
                    store.ClearDownloads(id);
                    return;
                }
            }

            await CompleteAsync(id, job, total, false, ct);
        }

        private Task<bool> IsPublishedAsync(Guid id, CancellationToken ct) => db.Courses.AnyAsync(course => course.Id == id, ct);

        private async Task DownloadAsync(Guid id, TransferManifest manifest, TransferSource source, long total, CancellationToken ct)
        {
            long completed = 0;
            foreach ((TransferAsset asset, string name) in manifest.Items())
            {
                string path = store.DownloadPath(id, asset);
                long saved = File.Exists(path) ? new FileInfo(path).Length : 0;
                await store.UpdateAsync(id, new(TransferPhase.Copying, completed + saved, total, null, manifest.Title, name), ct);
                for (int attempt = 1; ; attempt++)
                {
                    try
                    {
                        long previous = completed;
                        await peer.DownloadAsync(source, asset, path,
                            (offset, token) => store.UpdateAsync(id, new(TransferPhase.Copying, previous + offset, total, null, manifest.Title, name), token), ct);
                        break;
                    }
                    catch (Exception exception) when (attempt < 3 && Retryable(exception, ct))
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
                ?? throw new InvalidDataException("Invalid course import origin.");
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
