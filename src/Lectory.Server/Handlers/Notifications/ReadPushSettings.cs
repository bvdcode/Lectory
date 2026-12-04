// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Microsoft.EntityFrameworkCore;
using Lectory.Server.Models.Dto;
using Lectory.Server.Notifications;

namespace Lectory.Server.Handlers.Notifications
{
    internal record ReadPushSettings(Guid UserId, Guid? DeviceId) : IRequest<PushSettingsDto>;

    internal class ReadPushSettingsHandler(LectoryDbContext db, PushKeyStore keys) : IRequestHandler<ReadPushSettings, PushSettingsDto>
    {
        public async Task<PushSettingsDto> Handle(ReadPushSettings request, CancellationToken ct)
        {
            PushSigningKey key = await keys.GetAsync(ct);
            string? endpoint = request.DeviceId is Guid id
                ? await db.PushSubscriptions.Where(x => x.Id == id && x.UserId == request.UserId).Select(x => x.Endpoint)
                    .SingleOrDefaultAsync(ct)
                : null;
            return new(key.PublicKey, endpoint);
        }
    }
}
