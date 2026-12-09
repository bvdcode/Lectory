// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;

namespace Lectory.Server.Models.Requests
{
    public record UploadLessonDetails([Required, StringLength(120)] string Title, string? Description,
        Guid? LessonId = null, [StringLength(1024)] string? PreviousPath = null, bool? HasSensitiveContent = null);
}
