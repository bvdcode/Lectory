// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;

namespace Lectory.Server.Models
{
    public record WhisperSettings(
        [MaxLength(2048)] string Url,
        [MaxLength(256)] string Model,
        [MaxLength(4000)] string Prompt,
        [Range(1, 100)] int BatchSize = 100)
    {
        public const string DefaultModel = "Systran/faster-whisper-small";
        internal static readonly WhisperSettings Disabled = new("", DefaultModel, "");

        internal WhisperSettings Normalize() => new(Url.Trim(), string.IsNullOrWhiteSpace(Model) ? DefaultModel : Model.Trim(), Prompt.Trim(), BatchSize);

        internal Uri? Endpoint()
        {
            if (!Uri.TryCreate(Url, UriKind.Absolute, out Uri? endpoint) || endpoint.Scheme is not ("http" or "https")
                || endpoint.Host.Length == 0 || endpoint.UserInfo.Length != 0 || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0)
            {
                return null;
            }

            string path = endpoint.AbsolutePath.TrimEnd('/');
            if (!path.EndsWith("/v1/audio/transcriptions", StringComparison.Ordinal))
            {
                path += path.EndsWith("/v1", StringComparison.Ordinal) ? "/audio/transcriptions" : "/v1/audio/transcriptions";
            }
            return new UriBuilder(endpoint) { Path = path }.Uri;
        }

        internal Uri? ModelsEndpoint()
        {
            Uri? endpoint = Endpoint();
            return endpoint is null ? null : new Uri(endpoint, "../models");
        }
    }
}
