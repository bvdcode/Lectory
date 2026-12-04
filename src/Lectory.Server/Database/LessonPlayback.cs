// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.EntityFrameworkCore.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lectory.Server.Database
{
    [Table("lesson_playbacks")]
    [Index(nameof(UserId), nameof(LessonId), IsUnique = true)]
    public class LessonPlayback : BaseEntity<Guid>
    {
        public Guid UserId { get; set; }
        [ForeignKey(nameof(UserId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public User User { get; set; } = null!;
        public Guid LessonId { get; set; }
        [ForeignKey(nameof(LessonId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public Lesson Lesson { get; set; } = null!;

        public string VideoPath { get; set; } = null!;
        public long PositionMs { get; set; }
        public long[] Watched { get; set; } = [];
        public int Percent { get; set; }
        [ConcurrencyCheck]
        public Guid Revision { get; set; }
    }
}
