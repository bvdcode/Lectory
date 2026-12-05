// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services.Transfers;

namespace Lectory.Server.Handlers.Transfers
{
    internal record QueueCourseTransfer(string Ticket) : IRequest<Guid?>;

    internal class QueueCourseTransferHandler(TransferOriginPolicy policy, CourseTransferClient peer, TransferTickets tickets, TransferJobStore store,
        ILogger<QueueCourseTransferHandler> logger)
        : IRequestHandler<QueueCourseTransfer, Guid?>
    {
        public async Task<Guid?> Handle(QueueCourseTransfer request, CancellationToken ct)
        {
            if (tickets.ReadConfirmation(request.Ticket) is not TransferConfirmation confirmation
                || policy.ReadLink(confirmation.Link) is not TransferSource source)
            {
                return null;
            }

            if (await store.ReadProgressAsync(confirmation.Id, ct) is TransferProgress existing)
            {
                return existing.Phase is TransferPhase.Removing or TransferPhase.Removed ? null : confirmation.Id;
            }

            source = await peer.ResolveAsync(source, ct);
            TransferSourceResponse remote = await peer.ReadAsync(source, ct);
            if (remote.Revision != confirmation.Revision)
            {
                return null;
            }

            await store.CreateAsync(confirmation.Id, new(tickets.ProtectLink(confirmation.Link), remote.Manifest), ct);
            TransferJobState? queued = await store.ReadJobAsync(confirmation.Id, ct);
            if (queued is not null)
            {
                try
                {
                    await peer.ClaimAsync(source.ForJob(queued), ct);
                }
                catch (HttpRequestException exception)
                {
                    logger.LogInformation(exception, "Queued course import {ImportId} will verify its claim", confirmation.Id);
                }
            }

            return confirmation.Id;
        }
    }
}
