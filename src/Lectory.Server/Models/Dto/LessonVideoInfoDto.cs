// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Dto
{
    public record LessonVideoInfoDto(
        long SizeBytes,
        string Container,
        string VideoCodec,
        string[] AudioCodecs,
        int? Width,
        int? Height,
        double? DurationSeconds,
        double? FrameRate,
        bool MatchesRecommendedFormat);
}
