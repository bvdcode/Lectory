// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Text.Json.Serialization;

namespace Lectory.Server.Models
{
    [JsonConverter(typeof(JsonStringEnumConverter<WhisperLogStatus>))]
    public enum WhisperLogStatus
    {
        Processing,
        Saved,
        NoSpeech,
        Skipped,
        Failed,
        Interrupted,
        NoAudio,
        UncertainSpeech,
        Queued,
    }
}
