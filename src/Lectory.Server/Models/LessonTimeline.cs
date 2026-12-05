// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models
{
    internal record LessonTimeline(MediaFile Video, string Revision, long DurationMs)
    {
        private const int MaximumFrames = 120;
        private const int MinimumStepMs = 3_000;
        public const int Width = 160;
        public const int Height = 90;
        public const string FolderSuffix = ".timeline";

        public long StepMs => Math.Max(MinimumStepMs, (DurationMs + MaximumFrames - 1) / MaximumFrames);
        public int Count => (int)((DurationMs + StepMs - 1) / StepMs);

        public IEnumerable<SubtitleCue> Cues()
        {
            for (int index = 0; index < Count; index++)
            {
                long start = StepMs * index;
                string url = FormattableString.Invariant(
                    $"timeline/{index}?revision={Revision}#xywh=0,0,{Width},{Height}");
                yield return new SubtitleCue(start, Math.Min(DurationMs, start + StepMs), url);
            }
        }
    }
}
