// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Transfers
{
    internal record TransferJobState(string ProtectedLink, TransferManifest Manifest);
}
