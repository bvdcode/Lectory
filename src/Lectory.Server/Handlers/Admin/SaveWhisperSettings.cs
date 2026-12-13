// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;

namespace Lectory.Server.Handlers.Admin
{
    internal record SaveWhisperSettings(WhisperSettings Input) : IRequest<bool>;

    internal class SaveWhisperSettingsHandler(WhisperSettingsStore store) : IRequestHandler<SaveWhisperSettings, bool>
    {
        public async Task<bool> Handle(SaveWhisperSettings request, CancellationToken ct)
        {
            WhisperSettings settings = request.Input.Normalize();
            if (settings.Url.Length > 0 && settings.Endpoint() is null)
            {
                return false;
            }

            await store.WriteAsync(settings, ct);
            return true;
        }
    }
}
