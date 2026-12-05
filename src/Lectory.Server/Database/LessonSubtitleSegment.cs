// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.EntityFrameworkCore.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lectory.Server.Database
{
    [Table("lesson_subtitle_segments")]
    [Index(nameof(LessonId), nameof(VideoKey), nameof(Language), nameof(Fingerprint), nameof(Position),
        IsUnique = true, Name = TrackPositionIndex)]
    public class LessonSubtitleSegment : BaseEntity<Guid>
    {
        internal const string TrackPositionIndex = "uq_subtitle_track_position";
        internal const int MaxLanguageLength = 63;
        internal const int MaxNameLength = 200;

        private LessonSubtitleSegment() { }

        internal LessonSubtitleSegment(Guid id) => Id = id;

        public Guid LessonId { get; set; }

        [ForeignKey(nameof(LessonId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public Lesson Lesson { get; set; } = null!;

        [MaxLength(64)]
        public string VideoKey { get; set; } = null!;

        [MaxLength(MaxLanguageLength)]
        public string Language { get; set; } = null!;

        [MaxLength(64)]
        public string Fingerprint { get; set; } = null!;

        public int Position { get; set; }

        [MaxLength(MaxNameLength)]
        public string? Name { get; set; }

        public long StartMs { get; set; }
        public long EndMs { get; set; }

        public string Text { get; set; } = null!;
    }
}
