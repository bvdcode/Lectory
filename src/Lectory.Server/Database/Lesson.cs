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
        public Guid CategoryId { get; set; }

        [ForeignKey(nameof(CategoryId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public Category Category { get; set; } = null!;

        [MaxLength(120)]
        public string Title { get; set; } = null!;

        [MaxLength(2000)]
        public string? Description { get; set; }

        [MaxLength(1024)]
        public string VideoPath { get; set; } = null!;
    }
}
