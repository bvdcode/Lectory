// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal static class LessonRemoval
    {
        public static async Task<MediaRemoval> StageAsync(LectoryDbContext db, Guid courseId, Lesson[] lessons,
            bool wholeCourse, CancellationToken ct)
        {
            Guid[] ids = lessons.Select(lesson => lesson.Id).ToArray();
            if (ids.Length > 0)
            {
                db.LessonPlaybacks.RemoveRange(await db.LessonPlaybacks.Where(p => ids.Contains(p.LessonId)).ToArrayAsync(ct));
                db.LessonNotes.RemoveRange(await db.LessonNotes.Where(n => ids.Contains(n.LessonId)).ToArrayAsync(ct));
                db.LessonCompletions.RemoveRange(await db.LessonCompletions.Where(p => ids.Contains(p.LessonId)).ToArrayAsync(ct));
                db.LessonAttachments.RemoveRange(await db.LessonAttachments.Where(a => ids.Contains(a.LessonId)).ToArrayAsync(ct));
                db.LessonSubtitleSegments.RemoveRange(await db.LessonSubtitleSegments.Where(s => ids.Contains(s.LessonId)).ToArrayAsync(ct));
                db.WhisperLessonResults.RemoveRange(await db.WhisperLessonResults.Where(entry => ids.Contains(entry.LessonId)).ToArrayAsync(ct));
                db.Lessons.RemoveRange(lessons);
            }

            MediaRemoval removal = new()
            {
                CourseId = courseId,
                WholeCourse = wholeCourse,
                LessonIds = ids,
                VideoPaths = lessons.Select(lesson => lesson.VideoPath).OfType<string>().Distinct().ToArray(),
            };
            db.MediaRemovals.Add(removal);
            return removal;
        }
    }
}
