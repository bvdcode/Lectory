// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Lectory.Server.Models.Requests;

namespace Lectory.Server.Handlers.Notifications
{
    internal record RegisterPushDevice(Guid UserId, Guid? PreviousId, PushSubscriptionInput Input) : IRequest<Guid?>;

    internal class RegisterPushDeviceHandler(LectoryDbContext db, ILogger<RegisterPushDeviceHandler> logger)
        : IRequestHandler<RegisterPushDevice, Guid?>
    {
        public async Task<Guid?> Handle(RegisterPushDevice request, CancellationToken ct)
        {
            PushSubscriptionInput input = request.Input;
            PushSubscription? device = await db.PushSubscriptions.SingleOrDefaultAsync(x => x.Endpoint == input.Endpoint, ct);
            if (device is not null && (device.UserId != request.UserId
                || device.PublicKey != input.PublicKey || device.AuthSecret != input.AuthSecret))
            {
                return null;
            }
            if (request.PreviousId is Guid previousId && previousId != device?.Id)
            {
                PushSubscription? previous = await db.PushSubscriptions.SingleOrDefaultAsync(
                    x => x.Id == previousId && x.UserId == request.UserId, ct);
                if (previous is not null)
                {
                    db.Remove(previous);
                }
            }
            if (device is null)
            {
                device = new PushSubscription(Guid.NewGuid())
                {
                    UserId = request.UserId,
                    Endpoint = input.Endpoint,
                    PublicKey = input.PublicKey,
                    AuthSecret = input.AuthSecret,
                };
                db.PushSubscriptions.Add(device);
            }
            try
            {
                await db.SaveChangesAsync(ct);
                return device.Id;
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                logger.LogDebug("Concurrent push registration for an existing endpoint");
                return await db.PushSubscriptions.Where(x => x.Endpoint == input.Endpoint && x.UserId == request.UserId
                    && x.PublicKey == input.PublicKey && x.AuthSecret == input.AuthSecret).Select(x => (Guid?)x.Id)
                    .SingleOrDefaultAsync(ct);
            }
        }
    }
}
