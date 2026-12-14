// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Services;

namespace Lectory.Server.Extensions
{
    internal static class WhisperRegistration
    {
        public static IServiceCollection AddWhisperSubtitles(this IServiceCollection services)
        {
            services.AddScoped<WhisperSettingsStore>();
            services.AddScoped<WhisperLog>();
            services.AddHttpClient<WhisperClient>(client =>
            {
                client.Timeout = TimeSpan.FromHours(1);
                client.MaxResponseContentBufferSize = 8 * 1024 * 1024;
            }).RemoveAllLoggers().ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
            });
            return services;
        }
    }
}
