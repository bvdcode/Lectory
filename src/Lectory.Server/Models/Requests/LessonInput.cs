// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace Lectory.Server.Models.Requests
{
    public record LessonInput(
        [property: JsonPropertyName("categoryId")] Guid CourseId,
        [Required, StringLength(120)] string Title,
        string? Description,
        [Required, StringLength(1024)] string VideoPath,
        bool? HasSensitiveContent = null);
}
