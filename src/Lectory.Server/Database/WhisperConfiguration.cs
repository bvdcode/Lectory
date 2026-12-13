// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EasyExtensions.EntityFrameworkCore.Abstractions;

namespace Lectory.Server.Database
{
    [Table("whisper_configuration")]
    public class WhisperConfiguration : BaseEntity<Guid>
    {
        internal static readonly Guid InstanceId = Guid.Parse("f82826b9-2ed0-418f-aa7b-f6bfb6492a27");

        public WhisperConfiguration() { }

        internal WhisperConfiguration(Guid id) => Id = id;

        [MaxLength(2048)]
        public string Url { get; set; } = null!;
        [MaxLength(256)]
        public string Model { get; set; } = null!;
        [MaxLength(4000)]
        public string Prompt { get; set; } = null!;
        public int BatchSize { get; set; }
    }
}
