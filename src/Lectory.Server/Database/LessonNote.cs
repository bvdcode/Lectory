// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.EntityFrameworkCore.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lectory.Server.Database
{
    [Table("lesson_notes")]
    [Index(nameof(UserId), nameof(LessonId))]
    public class LessonNote : BaseEntity<Guid>
    {
        public Guid UserId { get; set; }
        [ForeignKey(nameof(UserId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public User User { get; set; } = null!;
        public Guid LessonId { get; set; }
        [ForeignKey(nameof(LessonId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public Lesson Lesson { get; set; } = null!;

        private LessonNote() { }
        internal LessonNote(Guid id) => Id = id;

        [MaxLength(4000)]
        public string Text { get; set; } = null!;
        public long AtMs { get; set; }
        [ConcurrencyCheck]
        public Guid Revision { get; set; }
    }
}
