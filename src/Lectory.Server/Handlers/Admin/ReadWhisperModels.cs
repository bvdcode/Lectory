// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Text.Json;
using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;

namespace Lectory.Server.Handlers.Admin
{
    internal record ReadWhisperModels(string Url) : IRequest<(bool ValidUrl, string[]? Models)>;

    internal class ReadWhisperModelsHandler(WhisperClient whisper, ILogger<ReadWhisperModelsHandler> logger)
        : IRequestHandler<ReadWhisperModels, (bool ValidUrl, string[]? Models)>
    {
        public async Task<(bool ValidUrl, string[]? Models)> Handle(ReadWhisperModels request, CancellationToken ct)
        {
            WhisperSettings settings = new(request.Url.Trim(), WhisperSettings.DefaultModel, "");
            if (settings.ModelsEndpoint() is not Uri endpoint)
            {
                return (false, null);
            }
            try
            {
                return (true, await whisper.ModelsAsync(endpoint, ct));
            }
            catch (Exception exception) when (exception is HttpRequestException or JsonException
                || (exception is OperationCanceledException && !ct.IsCancellationRequested))
            {
                logger.LogWarning(exception, "Could not list Whisper models");
                return (true, null);
            }
        }
    }
}
