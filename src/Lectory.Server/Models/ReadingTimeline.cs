// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Text;

namespace Lectory.Server.Models
{
    internal static class ReadingTimeline
    {
        public const string Path = "";
        private const int CharactersPerMinute = 1000;
        private const int MinimumDurationMs = 5000;

        public static long Duration(string? description)
        {
            long characters = 0;
            foreach (Rune character in (description ?? "").EnumerateRunes())
            {
                if (!Rune.IsWhiteSpace(character))
                {
                    characters++;
                }
            }
            return Math.Max(MinimumDurationMs, characters * 60_000 / CharactersPerMinute);
        }

        public static string Key(Guid lesson, long duration, Dictionary<string, string>? preferences)
            => WatchedTimeline.PlaybackKey(FormattableString.Invariant($"reading:{lesson:N}:{duration}"), preferences);

        public static long Resume(long position, int percent, long duration)
            => Math.Clamp(Math.Max(position, (duration * percent + 99) / 100), 0, duration);
    }
}
