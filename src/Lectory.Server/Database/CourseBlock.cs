// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EasyExtensions.EntityFrameworkCore.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Database
{
    [Table("course_blocks")]
    public class CourseBlock : BaseEntity<Guid>
    {
        public CourseBlock() { }

        internal CourseBlock(Guid id) => Id = id;

        public Guid CourseId { get; set; }
        [ForeignKey(nameof(CourseId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public Course Course { get; set; } = null!;
        [MaxLength(120)]
        public string Title { get; set; } = null!;
        public int Position { get; set; }
    }
}
