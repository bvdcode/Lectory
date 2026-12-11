// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Data;
using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Handlers.Auth;
using Lectory.Server.Hubs;
using Lectory.Server.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Lectory.Server.Handlers.Study
{
    internal record ResetStudyProgress(Guid UserId) : IRequest<LibraryWriteStatus>;

    internal class ResetStudyProgressHandler(LectoryDbContext db, IHubContext<StudyHub> hub)
        : IRequestHandler<ResetStudyProgress, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(ResetStudyProgress request, CancellationToken ct)
        {
            LibraryWriteStatus result = await new PreferenceWriteStrategy(db).ExecuteAsync(async token =>
            {
                db.ChangeTracker.Clear();
                await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
                User? user = await db.Users.FindAsync([request.UserId], token);
                if (user is null)
                {
                    return LibraryWriteStatus.Missing;
                }

                user.Preferences = new(user.Preferences ?? [])
                {
                    [WatchedTimeline.ResetPreference] = Guid.NewGuid().ToString("N"),
                };
                LessonPlayback[] playback = await db.LessonPlaybacks.Where(entry => entry.UserId == request.UserId).ToArrayAsync(token);
                LessonCompletion[] completed = await db.LessonCompletions.Where(entry => entry.UserId == request.UserId).ToArrayAsync(token);
                db.LessonPlaybacks.RemoveRange(playback);
                db.LessonCompletions.RemoveRange(completed);
                await db.SaveChangesAsync(token);
                await transaction.CommitAsync(token);
                return LibraryWriteStatus.Saved;
            }, ct);
            if (result == LibraryWriteStatus.Saved)
            {
                await hub.Clients.User(request.UserId.ToString()).SendAsync("ProgressReset", ct);
            }
            return result;
        }
    }
}
