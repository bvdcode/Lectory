// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Lectory.Server.Handlers.Notifications;

namespace Lectory.Server.Notifications
{
    internal static class SignInNotifications
    {
        public static void AfterResponse(HttpContext http, User user)
        {
            IServiceScopeFactory scopes = http.RequestServices.GetRequiredService<IServiceScopeFactory>();
            CancellationToken stopping = http.RequestServices.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
            SendSignInPush notification = new(user.Id, DateTime.UtcNow, user.Preferences?.GetValueOrDefault("language") ?? "auto");
            http.Response.OnCompleted(async () =>
            {
                await using AsyncServiceScope scope = scopes.CreateAsyncScope();
                try
                {
                    await scope.ServiceProvider.GetRequiredService<IMediator>().Send(notification, stopping);
                }
                catch (Exception ex) when (!stopping.IsCancellationRequested)
                {
                    scope.ServiceProvider.GetRequiredService<ILogger<WebPushSender>>()
                        .LogWarning("Sign-in notification failed ({ErrorType})", ex.GetType().Name);
                }
            });
        }
    }
}
