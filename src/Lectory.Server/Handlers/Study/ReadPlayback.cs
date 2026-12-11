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
                Preferences = db.Users.Where(user => user.Id == request.UserId).Select(user => user.Preferences).SingleOrDefault(),
                Saved = db.LessonPlaybacks.Where(p => p.LessonId == l.Id && p.UserId == request.UserId && p.VideoPath == l.VideoPath)
                    .Select(p => new { p.PositionMs, p.Watched, p.Percent }).SingleOrDefault(),
            }).SingleOrDefaultAsync(ct);
            return entry?.VideoPath is null ? null : new PlaybackDto(WatchedTimeline.PlaybackKey(entry.VideoPath, entry.Preferences), entry.Saved?.PositionMs ?? 0,
                entry.Saved?.Watched ?? [], entry.Saved?.Percent ?? 0);
        }
    }
}
