// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EasyExtensions.EntityFrameworkCore.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Database
{
    [Table("courses")]
    public class Course : BaseEntity<Guid>
    {
        public Course() { }

        internal Course(Guid id) => Id = id;

        [MaxLength(120)]
        public string Title { get; set; } = null!;

        [MaxLength(2000)]
        public string? Description { get; set; }

        [MaxLength(CourseClassification.LabelLimit)]
        public string? Category { get; set; }

        public string[]? Tags { get; set; }

        public bool HasSensitiveContent { get; set; }

        public Guid? AuthorId { get; set; }

        [ForeignKey(nameof(AuthorId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public CourseAuthor? Author { get; set; }

        [MaxLength(48), ConcurrencyCheck]
        public string? CoverVersion { get; set; }

        public ICollection<CourseBlock> Blocks { get; set; } = [];
        public ICollection<Lesson> Lessons { get; set; } = [];
    }
}
