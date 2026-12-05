// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Transfers
{
    public enum TransferPhase
    {
        Copying,
        Complete,
        Failed,
        Removing,
        Removed,
    }
}
