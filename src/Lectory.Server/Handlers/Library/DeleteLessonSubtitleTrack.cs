// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record DeleteLessonSubtitleTrack(Guid LessonId, string Language, string Fingerprint, string VideoKey)
        : IRequest<LibraryWriteStatus>;

    internal class DeleteLessonSubtitleTrackHandler(LectoryDbContext db, MediaLibrary media,
        ILogger<DeleteLessonSubtitleTrackHandler> logger) : IRequestHandler<DeleteLessonSubtitleTrack, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(DeleteLessonSubtitleTrack request, CancellationToken ct)
        {
            string? current = await SubtitleTrackQuery.CurrentVideoKeyAsync(db, media, request.LessonId, ct);
            if (current is null)
            {
                return LibraryWriteStatus.Missing;
            }
            if (current != request.VideoKey)
            {
                return LibraryWriteStatus.Changed;
            }

            LessonSubtitleSegment[] selected = await db.ForVideo(request.LessonId, current)
                .Where(segment => segment.Language == request.Language && segment.Fingerprint == request.Fingerprint)
                .ToArrayAsync(ct);
            if (selected.Length == 0)
            {
                return LibraryWriteStatus.Missing;
            }
            db.LessonSubtitleSegments.RemoveRange(selected);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                logger.LogInformation(exception, "Subtitle track changed for lesson {LessonId}", request.LessonId);
                return LibraryWriteStatus.Changed;
            }
            return LibraryWriteStatus.Saved;
        }
    }
}
