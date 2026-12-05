// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.EntityFrameworkCore.Abstractions;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lectory.Server.Database
{
    [Table("media_removals")]
    public class MediaRemoval : BaseEntity<Guid>
    {
        public Guid CourseId { get; set; }
        public bool WholeCourse { get; set; }
        public Guid[] LessonIds { get; set; } = [];
        public string[] VideoPaths { get; set; } = [];
    }
}
