// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal static class SubtitleTrackQuery
    {
        public static async Task<string?> CurrentVideoKeyAsync(
            LectoryDbContext db, MediaLibrary media, Guid lessonId, CancellationToken ct)
        {
            string? path = await db.Lessons.Where(lesson => lesson.Id == lessonId)
                .Select(lesson => lesson.VideoPath).SingleOrDefaultAsync(ct);
            return path is not null && media.FindFile(path) is MediaFile file ? file.ReadVideoRevision(path) : null;
        }

        public static IQueryable<LessonSubtitleSegment> ForVideo(
            this LectoryDbContext db, Guid lessonId, string videoKey) =>
            db.LessonSubtitleSegments.AsNoTracking()
                .Where(segment => segment.LessonId == lessonId && segment.VideoKey == videoKey);
    }
}
