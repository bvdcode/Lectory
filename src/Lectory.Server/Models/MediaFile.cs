// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models
{
    internal record MediaFile(string PhysicalPath, string ContentType)
    {
        public string ReadVideoRevision(string relativePath)
        {
            FileInfo source = new(PhysicalPath);
            return WatchedTimeline.VideoKey(FormattableString.Invariant(
                $"{relativePath}|{source.Length}|{source.LastWriteTimeUtc.Ticks}"));
        }
    }
}
