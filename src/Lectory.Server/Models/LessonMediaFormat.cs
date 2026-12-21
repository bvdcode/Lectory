// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Collections.Frozen;

namespace Lectory.Server.Models
{
    internal class LessonMediaFormat
    {
        public const string AudioExtension = ".m4a";
        public static LessonMediaFormat Audio { get; } = new(AudioExtension, "audio/mp4", "mp4", audioOnly: true);

        private static readonly FrozenDictionary<string, LessonMediaFormat> Formats = new LessonMediaFormat[]
        {
            new(".mp4", "video/mp4", "mp4"),
            new(".m4v", "video/mp4", "mp4"),
            new(".webm", "video/webm", "webm"),
            new(".ogv", "video/ogg", "ogg"),
            Audio,
        }.ToFrozenDictionary(format => format.Extension, StringComparer.Ordinal);

        private LessonMediaFormat(string extension, string contentType, string containerId, bool audioOnly = false)
        {
            Extension = extension;
            ContentType = contentType;
            ContainerId = containerId;
            AudioOnly = audioOnly;
        }

        public string Extension { get; }
        public string ContentType { get; }
        public string ContainerId { get; }
        public bool AudioOnly { get; }

        public static LessonMediaFormat? FromExtension(string extension) => Formats.GetValueOrDefault(extension);

        public static LessonMediaFormat? FromPath(string path) => FromExtension(Path.GetExtension(path).ToLowerInvariant());
    }
}
