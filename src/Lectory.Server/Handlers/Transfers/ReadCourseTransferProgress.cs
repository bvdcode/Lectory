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
        public Task<TransferProgress?> Handle(ReadCourseTransferProgress request, CancellationToken ct)
            => store.ReadProgressAsync(request.Id, ct);
    }
}
