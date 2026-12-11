// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Hubs;
using Lectory.Server.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Auth
{
    internal record ClearSensitiveCourseConfirmations(Guid UserId) : IRequest<bool>;

    internal class ClearSensitiveCourseConfirmationsHandler(LectoryDbContext db, IHubContext<StudyHub> hub)
        : IRequestHandler<ClearSensitiveCourseConfirmations, bool>
    {
        public async Task<bool> Handle(ClearSensitiveCourseConfirmations request, CancellationToken ct)
        {
            bool saved = await new PreferenceWriteStrategy(db).ExecuteAsync(async token =>
            {
                db.ChangeTracker.Clear();
                User? user = await db.Users.FindAsync([request.UserId], token);
                if (user is null)
                {
                    return false;
                }
                if (user.Preferences is { } preferences
                    && preferences.Keys.Any(key => UserPreferences.TryReadSensitiveCourse(key, out _)))
                {
                    user.Preferences = preferences.Where(entry => !UserPreferences.TryReadSensitiveCourse(entry.Key, out _))
                        .ToDictionary();
                    await db.SaveChangesAsync(token);
                }
                return true;
            }, ct);
            if (saved)
            {
                await hub.Clients.User(request.UserId.ToString()).SendAsync("ContentConfirmationsReset", ct);
            }
            return saved;
        }
    }
}
