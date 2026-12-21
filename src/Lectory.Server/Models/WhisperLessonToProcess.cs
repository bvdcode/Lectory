// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models
{
    internal record WhisperLessonToProcess(Guid Id, Guid CourseId, DateTime SortAt, string Path,
        string? SkippedRevision, string[] SubtitleRevisions);
}
