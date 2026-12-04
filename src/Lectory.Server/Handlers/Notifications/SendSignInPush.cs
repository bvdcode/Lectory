// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Text.Json;
using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Notifications;

namespace Lectory.Server.Handlers.Notifications
{
    internal record SendSignInPush(Guid UserId, DateTime OccurredAt, string Language) : IRequest<int>;

    internal class SendSignInPushHandler(PushDelivery delivery)
        : IRequestHandler<SendSignInPush, int>
    {
        private static readonly TimeSpan Lifetime = TimeSpan.FromDays(1);

        public Task<int> Handle(SendSignInPush request, CancellationToken ct)
        {
            DateTime expiresAt = request.OccurredAt + Lifetime;
            string payload = JsonSerializer.Serialize(new
            {
                type = "signIn", language = request.Language, occurredAt = request.OccurredAt,
            });
            return delivery.SendAsync(request.UserId, request.OccurredAt, expiresAt, "sign-in", payload, ct);
        }
    }
}
