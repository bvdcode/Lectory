// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Transfers
{
    internal record TransferSourceResponse(TransferManifest Manifest, string Revision);
}
