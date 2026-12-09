// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Dto
{
    public class CourseDto : CatalogEntryDto
    {
        public string? Description { get; init; }
        public string? CoverVersion { get; init; }
        public bool HasSensitiveContent { get; init; }
    }
}
