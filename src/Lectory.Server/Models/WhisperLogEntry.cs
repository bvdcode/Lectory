// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models
{
    public record WhisperLogEntry(Guid LessonId, string Title, DateTime At, WhisperLogStatus Status,
        string? Language = null, int? Segments = null, string? Detail = null);
}
