// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Models.Dto;

namespace Lectory.Server.Models.Dto
{
    public class CourseBlockDto : BaseDto<Guid>
    {
        public required string Title { get; init; }
        public int Position { get; init; }
    }
}
