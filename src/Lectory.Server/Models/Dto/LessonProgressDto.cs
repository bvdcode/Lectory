// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Dto
{
    public record LessonProgressDto(Guid LessonId, Guid CourseId, int Percent, DateTime LastStudiedAt);
}
