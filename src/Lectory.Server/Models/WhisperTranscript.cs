// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models
{
    internal record WhisperTranscript(string? Language, WhisperSegment[]? Segments, WhisperWord[]? Words);
}
