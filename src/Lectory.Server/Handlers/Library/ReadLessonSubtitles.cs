// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLessonSubtitles(Guid LessonId, string Language, string Fingerprint) : IRequest<string?>;

    internal class ReadLessonSubtitlesHandler(LectoryDbContext db, MediaLibrary media)
        : IRequestHandler<ReadLessonSubtitles, string?>
    {
        public async Task<string?> Handle(ReadLessonSubtitles request, CancellationToken ct)
        {
            string? videoKey = await SubtitleTrackQuery.CurrentVideoKeyAsync(db, media, request.LessonId, ct);
            if (videoKey is null)
            {
                return null;
            }

            SubtitleCue[] cues = await db.ForVideo(request.LessonId, videoKey)
                .Where(segment => segment.Language == request.Language && segment.Fingerprint == request.Fingerprint)
                .OrderBy(segment => segment.Position)
                .Select(segment => new SubtitleCue(segment.StartMs, segment.EndMs, segment.Text))
                .ToArrayAsync(ct);
            return cues.Length > 0 ? SubtitleFiles.WriteWebVtt(cues) : null;
        }
    }
}
