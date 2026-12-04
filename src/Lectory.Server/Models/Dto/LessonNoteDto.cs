// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Models.Dto;
namespace Lectory.Server.Models.Dto
{
    public class LessonNoteDto : BaseDto<Guid>
    {
        public required string Text { get; init; }
        public long AtMs { get; init; }
        public Guid Revision { get; init; }
    }
}
