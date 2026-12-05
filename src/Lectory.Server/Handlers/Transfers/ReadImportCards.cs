// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services.Transfers;

namespace Lectory.Server.Handlers.Transfers
{
    internal record ReadImportCards : IRequest<ImportCard[]>;

    internal class ReadImportCardsHandler(TransferJobStore store) : IRequestHandler<ReadImportCards, ImportCard[]>
    {
        public async Task<ImportCard[]> Handle(ReadImportCards request, CancellationToken ct)
        {
            List<ImportCard> cards = [];
            foreach (Guid id in store.Jobs(pendingOnly: false))
            {
                TransferProgress? progress = await store.ReadProgressAsync(id, ct);
                if (progress is null || progress.Phase is TransferPhase.Complete or TransferPhase.Removed)
                {
                    continue;
                }

                if (progress.Title is null && await store.ReadJobAsync(id, ct) is TransferJobState job)
                {
                    progress = progress with { Title = job.Manifest.Title };
                }
                if (progress.Title is not null)
                {
                    cards.Add(new(id, progress));
                }
            }

            return [.. cards];
        }
    }
}
