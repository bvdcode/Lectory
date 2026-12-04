// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using Lectory.Server.Handlers.Notifications;

namespace Lectory.Server.Notifications
{
    internal class PushDelivery(LectoryDbContext db, PushKeyStore keys, WebPushSender sender, IMediator mediator)
    {
        public async Task<int> SendAsync(Guid userId, DateTime occurredAt, DateTime expiresAt, string topic, string payload,
            CancellationToken ct)
        {
            List<PushSubscription> targets = await db.PushSubscriptions.AsNoTracking()
                .Where(device => device.UserId == userId && device.CreatedAt <= occurredAt).ToListAsync(ct);
            if (targets.Count == 0)
            {
                return 0;
            }
            PushSigningKey key = await keys.GetAsync(ct);
            string privateKey = keys.ReadPrivateKey(key);
            ConcurrentBag<Guid> retired = [];
            int accepted = 0;
            await Parallel.ForEachAsync(targets, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = ct },
                async (target, token) =>
                {
                    PushSendResult result = await sender.SendAsync(target, payload, topic, expiresAt, key.PublicKey, privateKey, token);
                    if (result == PushSendResult.SubscriptionExpired)
                    {
                        retired.Add(target.Id);
                    }
                    if (result == PushSendResult.Accepted)
                    {
                        Interlocked.Increment(ref accepted);
                    }
                });
            foreach (Guid id in retired)
            {
                await mediator.Send(new RemovePushDevice(id, userId), ct);
            }
            return accepted;
        }
    }
}
