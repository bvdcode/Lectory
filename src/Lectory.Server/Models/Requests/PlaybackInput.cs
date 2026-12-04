// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Requests
{
    public record PlaybackInput(string VideoKey, long PositionMs, long DurationMs, long[] Watched);
}
