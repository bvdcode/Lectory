// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.EntityFrameworkCore.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lectory.Server.Database
{
    [Table("course_export_claims")]
    [Index(nameof(LinkHash), IsUnique = true)]
    public class CourseExportClaim : BaseEntity<Guid>
    {
        [MaxLength(64)]
        public string LinkHash { get; set; } = null!;
        [MaxLength(64)]
        public string ReceiverHash { get; set; } = null!;
        public Guid CourseId { get; set; }
        [ForeignKey(nameof(CourseId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public Course Course { get; set; } = null!;
        public DateTime? ClosedAt { get; set; }
    }
}
