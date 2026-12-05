// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services.Transfers;

namespace Lectory.Server.Handlers.Transfers
{
    internal record ReadCourseTransferProgress(Guid Id) : IRequest<TransferProgress?>;

    internal class ReadCourseTransferProgressHandler(TransferJobStore store)
        : IRequestHandler<ReadCourseTransferProgress, TransferProgress?>
    {
        public async Task<TransferProgress?> Handle(ReadCourseTransferProgress request, CancellationToken ct)
        {
            TransferProgress? progress = await store.ReadProgressAsync(request.Id, ct);
            return progress?.Phase == TransferPhase.Removed ? null : progress;
        }
    }
}
