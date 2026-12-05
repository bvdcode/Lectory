// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Models.Dto;

namespace Lectory.Server.Models.Dto
{
    public class LessonAttachmentDto : BaseDto<Guid>
    {
        public required string Name { get; init; }
        public long SizeBytes { get; init; }
        public bool CanPreview => AttachmentPreview.ContentType(Name) is not null;
    }
}
