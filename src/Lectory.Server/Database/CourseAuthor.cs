// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EasyExtensions.EntityFrameworkCore.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Database
{
    [Table("course_authors")]
    [Index(nameof(NormalizedName), IsUnique = true)]
    public class CourseAuthor : BaseEntity<Guid>
    {
        public const int NameLimit = 120;
        public const string NameIndex = "IX_course_authors_NormalizedName";

        [MaxLength(NameLimit)]
        public string Name { get; set; } = null!;

        [MaxLength(NameLimit)]
        public string NormalizedName { get; set; } = null!;
    }
}
