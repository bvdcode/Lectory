// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;
namespace Lectory.Server.Models.Requests
{
    public record CourseBlockInput([Required, StringLength(120)] string Title, [Range(1, 10000)] int Position, Guid[] LessonIds);
}
