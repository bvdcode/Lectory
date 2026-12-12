// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Dto
{
    public record PlaybackDto(string VideoKey, long PositionMs, long[] Watched, int Percent, long? ReadingDurationMs = null);
}
