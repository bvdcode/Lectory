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
        TransferTickets tickets, TransferPeer peer, TransferJobStore store, TransferPublishFiles storage,
        ILogger<ProcessQueuedCourseTransfersHandler> logger) : IRequestHandler<ProcessQueuedCourseTransfers>
    {
        public async Task Handle(ProcessQueuedCourseTransfers request, CancellationToken ct)
        {
            foreach (Guid id in store.Pending())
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
            if (status?.Phase is TransferPhase.Complete or TransferPhase.Failed)
            {
                store.ClearDownloads(id);
                return;
            }

            long total = job.Manifest.Assets().Sum(asset => asset.Size);
            if (await IsPublishedAsync(id, ct))
            {
                await FinishAsync(id, new(TransferPhase.Complete, total, total, id), ct);
                return;
            }

            try
            {
                TransferSource source = policy.ReadLink(tickets.OpenLink(job.ProtectedLink))
                    ?? throw new InvalidDataException("Invalid course import origin.");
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
                    await FinishAsync(id, new(TransferPhase.Failed, 0, total, null), ct);
                    return;
                }
            }

            await FinishAsync(id, new(TransferPhase.Complete, total, total, id), ct);
        }

        private Task<bool> IsPublishedAsync(Guid id, CancellationToken ct) => db.Courses.AnyAsync(course => course.Id == id, ct);

        private async Task DownloadAsync(Guid id, TransferManifest manifest, TransferSource source, long total, CancellationToken ct)
        {
            long completed = 0;
            foreach (TransferAsset asset in manifest.Assets())
            {
                string path = store.DownloadPath(id, asset);
                for (int attempt = 1; ; attempt++)
                {
                    try
                    {
                        long previous = completed;
                        await peer.DownloadAsync(source, asset, path,
                            (offset, token) => store.UpdateAsync(id, new(TransferPhase.Copying, previous + offset, total, null), token), ct);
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

        private async Task FinishAsync(Guid id, TransferProgress status, CancellationToken ct)
        {
            await store.UpdateAsync(id, status, ct);
            store.ClearDownloads(id);
        }
    }
}
