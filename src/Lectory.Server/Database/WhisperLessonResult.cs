// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EasyExtensions.EntityFrameworkCore.Abstractions;
using Lectory.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Database
{
    [Table("whisper_lesson_results")]
    [Index(nameof(LessonId), IsUnique = true)]
    public class WhisperLessonResult : BaseEntity<Guid>
    {
        public Guid LessonId { get; set; }
        [ForeignKey(nameof(LessonId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public Lesson Lesson { get; set; } = null!;
        [MaxLength(64)]
        public string MediaRevision { get; set; } = null!;
        public WhisperLogStatus Status { get; set; }
        public Guid? GeneratedTrackId { get; set; }
        [MaxLength(LessonSubtitleSegment.MaxLanguageLength)]
        public string? Language { get; set; }
        public int? Segments { get; set; }
        [MaxLength(500)]
        public string? Detail { get; set; }
    }
}
