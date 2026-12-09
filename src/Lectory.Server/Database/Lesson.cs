// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EasyExtensions.EntityFrameworkCore.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Database
{
    [Table("lessons")]
    public class Lesson : BaseEntity<Guid>
    {
        public Lesson() { }

        internal Lesson(Guid uploadId) => Id = uploadId;

        public Guid? BlockId { get; set; }
        [ForeignKey(nameof(BlockId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public CourseBlock? Block { get; set; }

        public Guid CourseId { get; set; }

        [ForeignKey(nameof(CourseId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public Course Course { get; set; } = null!;

        [MaxLength(120)]
        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        public bool HasSensitiveContent { get; set; }

        [MaxLength(1024)]
        public string? VideoPath { get; set; }

        [ConcurrencyCheck]
        public Guid? QuizVersion { get; set; }
    }
}
