// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Transfers
{
    public record TransferPreview(string Title, string? Description, string? Author,
        int LessonCount, int BlockCount, long TotalBytes, string Confirmation);
}
