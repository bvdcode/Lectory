// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Text.Json.Serialization;

namespace Lectory.Server.Models.Dto
{
    public record CourseShelfDto([property: JsonPropertyName("category")] CourseDto Course, LessonDto[] Lessons, CourseBlockDto[] Blocks);
}
