// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;

namespace Lectory.Server.Handlers.Library
{
    internal record SaveWhisperSubtitles(WhisperCandidate Candidate, string Language, SubtitleCue[] Cues) : IRequest<LibraryWriteStatus>;
}
