// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;

namespace Lectory.Server.Models.Requests
{
    public record CourseInput(
        [Required, StringLength(120)] string Title,
        [StringLength(2000)] string? Description,
        [StringLength(CourseAuthor.NameLimit)] string? AuthorName = null,
        [StringLength(CourseInput.MaximumEncodedCoverLength)] string? CoverData = null,
        bool RemoveCover = false,
        string? Category = null, string[]? Tags = null, bool? HasSensitiveContent = null)
    {
        internal const int MaximumCoverBytes = 4 * 1024 * 1024;
        internal const int MaximumEncodedCoverLength = (MaximumCoverBytes + 2) / 3 * 4;
        internal const int MaximumRequestBytes = MaximumEncodedCoverLength + 32 * 1024;
    }
}
