// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Text.Json.Serialization;

namespace Lectory.Server.Models
{
    internal record WhisperSegment(double Start, double End, string? Text,
        [property: JsonPropertyName("no_speech_prob")] double? NoSpeechProbability = null);
}
