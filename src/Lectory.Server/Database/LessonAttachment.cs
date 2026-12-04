// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.EntityFrameworkCore.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lectory.Server.Database
{
    [Table("lesson_attachments")]
    public class LessonAttachment : BaseEntity<Guid>
    {
        internal const int MaxNameLength = 200;

        private LessonAttachment() { }

        internal LessonAttachment(Guid id) => Id = id;

        public Guid LessonId { get; set; }

        [ForeignKey(nameof(LessonId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public Lesson Lesson { get; set; } = null!;

        public Guid StorageId { get; set; }

        [MaxLength(MaxNameLength)]
        public string Name { get; set; } = null!;

        public long SizeBytes { get; set; }
    }
}
