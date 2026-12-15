// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Database;

namespace Lectory.Server.Models
{
    internal record WhisperCandidate(Guid Id, Guid CourseId, MediaFile File, string Revision,
        string? RequestedLanguage = null, LessonSubtitleSegment? Previous = null)
    {
        public const string TrackName = "Whisper";
    }
}
