// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EasyExtensions.EntityFrameworkCore.Abstractions;

namespace Lectory.Server.Database
{
    [Table("categories")]
    public class Category : BaseEntity<Guid>
    {
        [MaxLength(120)]
        public string Title { get; set; } = null!;

        [MaxLength(2000)]
        public string? Description { get; set; }

        public ICollection<Lesson> Lessons { get; set; } = [];
    }
}
