// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Dto
{
    public record LibrarySearchHitDto(Guid CourseId, Guid? LessonId, Guid? NoteId, string Title, string? Context, string? Match);
}
