// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Models.Dto;

namespace Lectory.Server.Models.Dto
{
    public class LessonDto : BaseDto<Guid>
    {
        public Guid CategoryId { get; init; }
        public required string CategoryTitle { get; init; }
        public required string Title { get; init; }
        public string? Description { get; init; }
        public string? VideoPath { get; init; }
    }
}
