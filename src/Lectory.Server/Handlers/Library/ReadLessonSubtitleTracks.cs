// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLessonSubtitleTracks(Guid LessonId) : IRequest<LessonSubtitleTrackDto[]?>;

    internal class ReadLessonSubtitleTracksHandler(LectoryDbContext db, MediaLibrary media)
        : IRequestHandler<ReadLessonSubtitleTracks, LessonSubtitleTrackDto[]?>
    {
        public async Task<LessonSubtitleTrackDto[]?> Handle(ReadLessonSubtitleTracks request, CancellationToken ct)
        {
            string? videoKey = await SubtitleTrackQuery.CurrentVideoKeyAsync(db, media, request.LessonId, ct);
            if (videoKey is null)
            {
                return null;
            }

            return await db.ForVideo(request.LessonId, videoKey)
                .Where(segment => segment.Position == 0)
                .OrderBy(segment => segment.Language).ThenBy(segment => segment.Name).ThenBy(segment => segment.Fingerprint)
                .Select(segment => new LessonSubtitleTrackDto(segment.Language, segment.Fingerprint, segment.Name!, segment.VideoKey))
                .ToArrayAsync(ct);
        }
    }
}
