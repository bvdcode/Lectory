// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;
using Lectory.Server.Hubs;
using Lectory.Server.Models;
using Lectory.Server.Models.Requests;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using System.Data;

namespace Lectory.Server.Handlers.Study
{
    internal record SavePlayback(Guid UserId, Guid LessonId, PlaybackInput Input) : IRequest<LibraryWriteStatus>;

    internal class SavePlaybackHandler(LectoryDbContext db, IHubContext<StudyHub> hub, ILogger<SavePlaybackHandler> logger)
        : IRequestHandler<SavePlayback, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(SavePlayback request, CancellationToken ct)
        {
            PlaybackInput input = request.Input;
            if (input.PositionMs < 0 || input.PositionMs > input.DurationMs || !WatchedTimeline.IsValid(input.Watched, input.DurationMs))
            {
                return LibraryWriteStatus.InvalidInput;
            }
            for (int attempt = 0; attempt < 3; attempt++)
            {
                await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                Dictionary<string, string>? preferences = await db.Users.Where(user => user.Id == request.UserId)
                    .Select(user => user.Preferences).SingleOrDefaultAsync(ct);
                var lesson = await db.Lessons.Where(l => l.Id == request.LessonId)
                    .Select(l => new { l.VideoPath, l.CourseId }).SingleOrDefaultAsync(ct);
                if (lesson?.VideoPath is null)
                {
                    return LibraryWriteStatus.Missing;
                }
                if (WatchedTimeline.PlaybackKey(lesson.VideoPath, preferences) != input.VideoKey)
                {
                    return LibraryWriteStatus.Changed;
                }

                LessonPlayback? entry = await db.LessonPlaybacks.SingleOrDefaultAsync(p =>
                    p.UserId == request.UserId && p.LessonId == request.LessonId, ct);
                if (entry is null)
                {
                    entry = new LessonPlayback { UserId = request.UserId, LessonId = request.LessonId };
                    db.LessonPlaybacks.Add(entry);
                }
                bool sameVideo = entry.VideoPath == lesson.VideoPath;
                int previous = sameVideo ? entry.Percent : 0;
                entry.Watched = WatchedTimeline.Merge(sameVideo ? entry.Watched : [], input.Watched);
                entry.VideoPath = lesson.VideoPath;
                entry.PositionMs = input.PositionMs;
                entry.Percent = Math.Max(previous, WatchedTimeline.Percent(entry.Watched, input.DurationMs));
                entry.Revision = Guid.NewGuid();
                try
                {
                    await db.SaveChangesAsync(ct);
                    await transaction.CommitAsync(ct);
                }
                catch (Exception exception) when (exception is DbUpdateConcurrencyException
                    or PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
                    || exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.SerializationFailure })
                {
                    logger.LogDebug(exception, "Concurrent playback update for lesson {LessonId}", request.LessonId);
                    db.ChangeTracker.Clear();
                    continue;
                }
                catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
                {
                    logger.LogInformation(exception, "Playback target was removed for lesson {LessonId}", request.LessonId);
                    return LibraryWriteStatus.Missing;
                }
                if (previous != entry.Percent)
                {
                    await hub.Clients.User(request.UserId.ToString()).SendAsync("ProgressChanged",
                        new LessonProgressDto(entry.LessonId, lesson.CourseId, entry.Percent, entry.UpdatedAt), ct);
                }
                return LibraryWriteStatus.Saved;
            }
            return LibraryWriteStatus.Changed;
        }
    }
}
