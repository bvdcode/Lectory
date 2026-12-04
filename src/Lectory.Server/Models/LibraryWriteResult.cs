// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models
{
    internal record LibraryWriteResult(LibraryWriteStatus Status, Guid? Id = null);
}
