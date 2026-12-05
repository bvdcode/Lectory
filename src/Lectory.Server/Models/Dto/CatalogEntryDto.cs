// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Models.Dto;

namespace Lectory.Server.Models.Dto
{
    public class CatalogEntryDto : BaseDto<Guid>
    {
        public required string Title { get; init; }
        public string? Category { get; init; }
        public string[]? Tags { get; init; }
        public string? AuthorName { get; init; }
        public int LessonCount { get; init; }
    }
}
