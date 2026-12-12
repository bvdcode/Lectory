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
                    .Select(l => new
                    {
                        l.VideoPath,
                        l.CourseId,
                        l.QuizVersion,
                        Description = l.VideoPath == null && l.QuizVersion == null ? l.Description : null,
                    }).SingleOrDefaultAsync(ct);
                if (lesson is null || (lesson.VideoPath is null && lesson.QuizVersion is not null))
                {
                    return LibraryWriteStatus.Missing;
                }
                bool reading = lesson.VideoPath is null;
                string path = lesson.VideoPath ?? ReadingTimeline.Path;
                long duration = reading ? ReadingTimeline.Duration(lesson.Description) : input.DurationMs;
                string key = reading ? ReadingTimeline.Key(request.LessonId, duration, preferences)
                    : WatchedTimeline.PlaybackKey(path, preferences);
                if (key != input.VideoKey || duration != input.DurationMs)
                {
                    return LibraryWriteStatus.Changed;
                }
                if (reading)
                {
                    if (input.Watched.Length != 0)
                    {
                        return LibraryWriteStatus.InvalidInput;
                    }
                    if (await db.LessonCompletions.AnyAsync(p => p.LessonId == request.LessonId
                        && p.UserId == request.UserId && p.Version == request.LessonId, ct))
                    {
                        return LibraryWriteStatus.Saved;
                    }
                }

                LessonPlayback? entry = await db.LessonPlaybacks.SingleOrDefaultAsync(p =>
                    p.UserId == request.UserId && p.LessonId == request.LessonId, ct);
                if (entry is null)
                {
                    entry = new LessonPlayback { UserId = request.UserId, LessonId = request.LessonId };
                    db.LessonPlaybacks.Add(entry);
                }
                bool sameSource = entry.VideoPath == path;
                int previous = sameSource ? entry.Percent : 0;
                entry.Watched = reading ? [] : WatchedTimeline.Merge(sameSource ? entry.Watched : [], input.Watched);
                entry.VideoPath = path;
                entry.PositionMs = reading
                    ? Math.Max(input.PositionMs, ReadingTimeline.Resume(sameSource ? entry.PositionMs : 0, previous, duration))
                    : input.PositionMs;
                int percent = reading ? (int)(entry.PositionMs * 100 / duration) : WatchedTimeline.Percent(entry.Watched, duration);
                entry.Percent = Math.Max(previous, percent);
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
