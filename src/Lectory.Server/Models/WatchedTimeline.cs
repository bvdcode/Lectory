// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Security.Cryptography;
using System.Text;

namespace Lectory.Server.Models
{
    internal static class WatchedTimeline
    {
        internal const string ResetPreference = "study-reset";

        public static string VideoKey(string path) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path)));

        public static string PlaybackKey(string path, Dictionary<string, string>? preferences)
            => preferences?.GetValueOrDefault(ResetPreference) is string reset
                ? VideoKey($"{reset}:{path}") : VideoKey(path);

        public static bool IsValid(long[] ranges, long duration)
        {
            if (duration <= 0 || duration > TimeSpan.MaxValue.TotalMilliseconds || ranges.Length % 2 != 0)
            {
                return false;
            }
            for (int i = 0; i < ranges.Length; i += 2)
            {
                if (ranges[i] < 0 || ranges[i] >= ranges[i + 1] || ranges[i + 1] > duration)
                {
                    return false;
                }
            }
            return true;
        }

        public static long[] Merge(long[] saved, long[] incoming)
        {
            List<(long Start, long End)> intervals = [];
            foreach (long[] source in new[] { saved, incoming })
            {
                for (int i = 0; i < source.Length; i += 2)
                {
                    intervals.Add((source[i], source[i + 1]));
                }
            }
            List<long> merged = [];
            foreach ((long start, long end) in intervals.OrderBy(span => span.Start))
            {
                if (merged.Count == 0 || start > merged[^1])
                {
                    merged.Add(start);
                    merged.Add(end);
                }
                else
                {
                    merged[^1] = Math.Max(merged[^1], end);
                }
            }
            return [.. merged];
        }

        public static int Percent(long[] ranges, long duration)
        {
            long watched = 0;
            for (int i = 0; i < ranges.Length; i += 2)
            {
                watched += Math.Max(0, Math.Min(duration, ranges[i + 1]) - ranges[i]);
            }
            if (watched == 0)
            {
                return 0;
            }
            return watched * 10 >= duration * 9 ? 100 : Math.Max(1, (int)(watched * 100 / duration));
        }
    }
}
