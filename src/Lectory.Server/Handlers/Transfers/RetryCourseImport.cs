// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services.Transfers;

namespace Lectory.Server.Handlers.Transfers
{
    internal record RetryCourseImport(Guid Id) : IRequest<LibraryWriteStatus>;

    internal class RetryCourseImportHandler(TransferJobStore store) : IRequestHandler<RetryCourseImport, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(RetryCourseImport request, CancellationToken ct)
        {
            TransferProgress? progress = await store.ReadProgressAsync(request.Id, ct);
            if (progress is null || progress.Phase == TransferPhase.Removed)
            {
                return LibraryWriteStatus.Missing;
            }

            await using FileStream? lease = store.TryLease(request.Id);
            if (lease is null)
            {
                return LibraryWriteStatus.Changed;
            }

            progress = await store.ReadProgressAsync(request.Id, ct);
            if (progress is not { Phase: TransferPhase.Failed, CanRetry: true }
                || await store.ReadJobAsync(request.Id, ct) is null)
            {
                return LibraryWriteStatus.Changed;
            }

            await store.UpdateAsync(request.Id, progress with { Phase = TransferPhase.Copying, Failure = null, CanRetry = false }, ct);
            return LibraryWriteStatus.Saved;
        }
    }
}
