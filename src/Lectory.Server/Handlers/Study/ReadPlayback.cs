// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;
using Lectory.Server.Models;

namespace Lectory.Server.Handlers.Study
{
    internal record ReadPlayback(Guid UserId, Guid LessonId) : IRequest<PlaybackDto?>;
    internal class ReadPlaybackHandler(LectoryDbContext db) : IRequestHandler<ReadPlayback, PlaybackDto?>
    {
        public async Task<PlaybackDto?> Handle(ReadPlayback request, CancellationToken ct)
        {
            var entry = await db.Lessons.Where(l => l.Id == request.LessonId).Select(l => new
            {
                l.VideoPath,
                l.QuizVersion,
                Description = l.VideoPath == null && l.QuizVersion == null ? l.Description : null,
                Preferences = db.Users.Where(user => user.Id == request.UserId).Select(user => user.Preferences).SingleOrDefault(),
                TextCompleted = l.VideoPath == null && l.QuizVersion == null && db.LessonCompletions.Any(p =>
                    p.LessonId == l.Id && p.UserId == request.UserId && p.Version == l.Id),
                Saved = db.LessonPlaybacks.Where(p => p.LessonId == l.Id && p.UserId == request.UserId
                    && p.VideoPath == (l.VideoPath ?? ReadingTimeline.Path))
                    .Select(p => new { p.PositionMs, p.Watched, p.Percent }).SingleOrDefault(),
            }).SingleOrDefaultAsync(ct);
            if (entry is null)
            {
                return null;
            }
            if (entry.VideoPath is string path)
            {
                return new PlaybackDto(WatchedTimeline.PlaybackKey(path, entry.Preferences),
                    entry.Saved?.PositionMs ?? 0, entry.Saved?.Watched ?? [], entry.Saved?.Percent ?? 0);
            }
            if (entry.QuizVersion is not null)
            {
                return null;
            }
            long duration = ReadingTimeline.Duration(entry.Description);
            int percent = entry.TextCompleted ? 100 : entry.Saved?.Percent ?? 0;
            long position = ReadingTimeline.Resume(entry.Saved?.PositionMs ?? 0, percent, duration);
            return new PlaybackDto(ReadingTimeline.Key(request.LessonId, duration, entry.Preferences), position, [], percent, duration);
        }
    }
}
