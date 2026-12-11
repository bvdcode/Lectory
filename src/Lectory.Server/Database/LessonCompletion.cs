// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations.Schema;
using EasyExtensions.EntityFrameworkCore.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Database
{
    [Table("quiz_passes"), Index(nameof(UserId), nameof(LessonId), nameof(Version), IsUnique = true)]
    public class LessonCompletion : BaseEntity<Guid>
    {
        public Guid UserId { get; set; }
        [ForeignKey(nameof(UserId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public User User { get; set; } = null!;
        public Guid LessonId { get; set; }
        [ForeignKey(nameof(LessonId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public Lesson Lesson { get; set; } = null!;
        public Guid Version { get; set; }
    }
}
