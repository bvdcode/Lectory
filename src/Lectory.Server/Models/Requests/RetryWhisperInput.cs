// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;

namespace Lectory.Server.Models.Requests
{
    public record RetryWhisperInput(DateTimeOffset At, [MaxLength(3)] string? Language);
}
