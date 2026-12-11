// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Models.Dto;

using System.Text.Json.Serialization;

namespace Lectory.Server.Models.Dto
{
    public class LessonDto : BaseDto<Guid>
    {
        [JsonPropertyName("categoryId")]
        public Guid CourseId { get; init; }
        [JsonPropertyName("categoryTitle")]
        public required string CourseTitle { get; init; }
        public bool CourseHasSensitiveContent { get; init; }
        public bool HasSensitiveContent { get; init; }
        public required string Title { get; init; }
        public string? Description { get; init; }
        public Guid? BlockId { get; init; }
        public DateTime? UpdatedAtVersion { get; init; }
        public string? CoverVersion { get; set; }
        public Guid? QuizVersion { get; init; }
        public bool IsText { get; init; }
        public bool IsAudio { get; init; }
        public string? VideoPath { get; init; }
        public int AttachmentCount { get; init; }
    }
}
