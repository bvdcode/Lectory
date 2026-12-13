// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;

namespace Lectory.Server.Handlers.Admin
{
    internal record ReadWhisperSettings : IRequest<WhisperSettings>;

    internal class ReadWhisperSettingsHandler(WhisperSettingsStore store) : IRequestHandler<ReadWhisperSettings, WhisperSettings>
    {
        public Task<WhisperSettings> Handle(ReadWhisperSettings request, CancellationToken ct) => store.ReadAsync(ct);
    }
}
