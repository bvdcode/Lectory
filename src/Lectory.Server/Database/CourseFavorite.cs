// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.EntityFrameworkCore.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lectory.Server.Database
{
    [Table("course_favorites")]
    [Index(nameof(UserId), nameof(CourseId), IsUnique = true)]
    public class CourseFavorite : BaseEntity<Guid>
    {
        public Guid UserId { get; set; }
        [ForeignKey(nameof(UserId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public User User { get; set; } = null!;

        public Guid CourseId { get; set; }
        [ForeignKey(nameof(CourseId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public Course Course { get; set; } = null!;
    }
}
