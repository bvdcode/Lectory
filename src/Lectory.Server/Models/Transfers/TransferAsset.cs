// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Transfers
{
    internal record TransferAsset(TransferFileKind Kind, Guid Id, string Name, long Size, string Revision);
}
