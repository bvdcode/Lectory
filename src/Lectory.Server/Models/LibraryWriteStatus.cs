// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models
{
    internal enum LibraryWriteStatus
    {
        Saved,
        Missing,
        CourseNotEmpty,
        InvalidInput,
        Changed,
        StorageUnavailable,
    }
}
