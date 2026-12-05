// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Transfers
{
    internal record TransferSource(Uri Origin, string Token, string? Receiver = null, bool Local = false)
    {
        public TransferSource ForJob(TransferJobState job) =>
            this with { Receiver = Services.Transfers.TransferTickets.Fingerprint(job.ProtectedLink) };
    }
}
