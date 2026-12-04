// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Notifications
{
    internal record RemovePushDevice(Guid Id, Guid UserId, bool PreviousAccount = false) : IRequest<int>;

    internal class RemovePushDeviceHandler(LectoryDbContext db, ILogger<RemovePushDeviceHandler> logger) : IRequestHandler<RemovePushDevice, int>
    {
        public async Task<int> Handle(RemovePushDevice request, CancellationToken ct)
        {
            PushSubscription? device = await db.PushSubscriptions.SingleOrDefaultAsync(x => x.Id == request.Id
                && (request.PreviousAccount ? x.UserId != request.UserId : x.UserId == request.UserId), ct);
            if (device is null)
            {
                return 0;
            }
            db.Remove(device);
            try
            {
                return await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                logger.LogDebug("Push subscription was already removed");
                db.Entry(device).State = EntityState.Detached;
                return 0;
            }
        }
    }
}
