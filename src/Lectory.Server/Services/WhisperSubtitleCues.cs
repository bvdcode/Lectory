// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Text;
using Lectory.Server.Models;

namespace Lectory.Server.Services
{
    internal static class WhisperSubtitleCues
    {
        private const int LineLength = 42;
        private const int MaxCueMs = 5_500;
        private const int MaxWordMs = 3_000;
        private const int PauseMs = 700;
        private const int SentenceCueMs = 1_000;
        private const string ClosingPunctuation = ",.;:!?…)]}»。，、？！：；」』";
        private const string SentenceEnd = ".!?…。？！";

        public static IEnumerable<SubtitleCue> Create(WhisperTranscript transcript, long offsetMs)
        {
            IEnumerable<SubtitleCue> cues;
            if (transcript.Words is { Length: > 0 } words
                && words.All(word => word is not null && ValidTiming(word.Start, word.End)
                    && word.Word is not null && !word.Word.Contains('\0')))
            {
                cues = GroupWords(words, offsetMs, NeedsInsertedSpaces(transcript, words));
            }
            else if (transcript.Segments is { } segments)
            {
                cues = ReadSegments(segments, offsetMs);
            }
            else
            {
                throw new InvalidDataException("Whisper did not return timestamped segments.");
            }
            return cues.Where(cue => cue.EndMs > 0)
                .Select(cue => cue.StartMs < 0 ? cue with { StartMs = 0 } : cue);
        }

        private static bool NeedsInsertedSpaces(WhisperTranscript transcript, WhisperWord[] words) =>
            !words.Any(word => word.Word is { Length: > 0 } text && char.IsWhiteSpace(text[0]))
            && transcript.Segments?.Any(segment => segment?.Text?.Trim().Contains(' ') == true) == true;

        private static IEnumerable<SubtitleCue> GroupWords(WhisperWord[] words, long offsetMs, bool insertSpaces)
        {
            StringBuilder cue = new();
            long start = 0;
            long end = 0;
            int lineLength = 0;
            bool secondLine = false;
            bool sentenceEnded = false;

            foreach (WhisperWord word in words)
            {
                string raw = word.Word!.ReplaceLineEndings(" ");
                string text = raw.Trim();
                if (text.Length == 0)
                {
                    continue;
                }

                long wordStart = ToMilliseconds(word.Start, offsetMs);
                long wordEnd = Math.Clamp(ToMilliseconds(word.End, offsetMs), wordStart + 1, wordStart + MaxWordMs);
                bool closes = ClosingPunctuation.Contains(text[0]);
                bool spaced = !closes && (insertSpaces || char.IsWhiteSpace(raw[0]));
                int extra = text.Length + (spaced ? 1 : 0);
                bool lineFull = lineLength > 0 && lineLength + extra > LineLength && !closes;
                if (cue.Length > 0 && (wordStart - end >= PauseMs || wordEnd - start > MaxCueMs
                    || sentenceEnded && !closes && end - start >= SentenceCueMs || lineFull && secondLine))
                {
                    yield return new SubtitleCue(start, Math.Clamp(wordStart, start + 1, end), cue.ToString());
                    cue.Clear();
                    secondLine = false;
                    lineLength = 0;
                    lineFull = false;
                }

                if (cue.Length == 0)
                {
                    start = wordStart;
                    end = wordEnd;
                }
                else if (lineFull)
                {
                    cue.Append('\n');
                    lineLength = 0;
                    secondLine = true;
                }
                else if (spaced)
                {
                    cue.Append(' ');
                    lineLength++;
                }

                cue.Append(text);
                lineLength += text.Length;
                end = Math.Max(end, wordEnd);
                string ending = text.TrimEnd('"', '\'', ')', '»', '”', '」', '』');
                if (ending.Length > 0)
                {
                    sentenceEnded = SentenceEnd.Contains(ending[^1]);
                }
            }

            if (cue.Length > 0)
            {
                yield return new SubtitleCue(start, end, cue.ToString());
            }
        }

        private static IEnumerable<SubtitleCue> ReadSegments(WhisperSegment[] segments, long offsetMs)
        {
            foreach (WhisperSegment segment in segments)
            {
                if (segment is null || segment.Text?.ReplaceLineEndings(" ").Trim() is not { Length: > 0 } text
                    || text.Contains('\0') || !ValidTiming(segment.Start, segment.End))
                {
                    continue;
                }
                long start = ToMilliseconds(segment.Start, offsetMs);
                long end = ToMilliseconds(segment.End, offsetMs);
                if (end > start)
                {
                    yield return new SubtitleCue(start, end, text);
                }
            }
        }

        private static bool ValidTiming(double start, double end) =>
            double.IsFinite(start) && double.IsFinite(end) && start >= 0 && end >= start && end <= TimeSpan.MaxValue.TotalSeconds;

        private static long ToMilliseconds(double time, long offsetMs) => offsetMs + (long)Math.Round(time * 1000);
    }
}
