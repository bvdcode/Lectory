// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Transfers
{
    public record TransferProgress(TransferPhase Phase, long CopiedBytes, long TotalBytes, Guid? CourseId, string? Title = null, string? CurrentItem = null, TransferFailure? Failure = null, bool CanRetry = false);
}
