// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models
{
    internal record WhisperTranscript(string? Language, WhisperSegment[]? Segments, WhisperWord[]? Words, double? Duration = null)
    {
        private const double MinNoSpeechProbability = 0.4;
        private const double MaxSpeechSeconds = 1.5;
        private const double MaxSpeechFraction = 0.05;
        private const int MaxWords = 2;

        public WhisperSegment? UncertainSegment()
        {
            if (Duration is not double duration || !double.IsFinite(duration)
                || Segments is not [{ NoSpeechProbability: >= MinNoSpeechProbability and <= 1 } segment]
                || segment.Start < 0 || segment.End > duration || Words is { Length: > MaxWords }
                || string.IsNullOrWhiteSpace(segment.Text)
                || segment.Text.Split((char[]?)null, MaxWords + 1, StringSplitOptions.RemoveEmptyEntries).Length > MaxWords)
            {
                return null;
            }

            double seconds = segment.End - segment.Start;
            return seconds is > 0 and <= MaxSpeechSeconds && seconds <= duration * MaxSpeechFraction ? segment : null;
        }
    }
}
