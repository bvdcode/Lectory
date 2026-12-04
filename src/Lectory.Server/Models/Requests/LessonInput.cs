// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;

namespace Lectory.Server.Models.Requests
{
    public record LessonInput(
        Guid CategoryId,
        [Required, StringLength(120)] string Title,
        [StringLength(2000)] string? Description,
        [Required, StringLength(1024)] string VideoPath);
}
