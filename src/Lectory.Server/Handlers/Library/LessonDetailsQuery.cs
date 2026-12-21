// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using Lectory.Server.Models.Dto;

namespace Lectory.Server.Handlers.Library
{
    internal static class LessonDetailsQuery
    {
        public static IQueryable<LessonDto> SelectDetails(this IQueryable<Lesson> lessons, LectoryDbContext db, bool includeVideoPath)
            => lessons.Select(lesson => new LessonDto
            {
                Id = lesson.Id,
                CourseId = lesson.CourseId,
                CourseTitle = lesson.Course.Title,
                CourseHasSensitiveContent = lesson.Course.HasSensitiveContent,
                HasSensitiveContent = lesson.HasSensitiveContent,
                Title = lesson.Title,
                QuizVersion = lesson.QuizVersion,
                IsText = lesson.QuizVersion == null && lesson.VideoPath == null,
                IsAudio = lesson.VideoPath != null && lesson.VideoPath.ToLower().EndsWith(LessonMediaFormat.AudioExtension),
                BlockId = lesson.BlockId,
                UpdatedAtVersion = lesson.UpdatedAt,
                Description = lesson.Description,
                VideoPath = includeVideoPath ? lesson.VideoPath : null,
                AttachmentCount = db.LessonAttachments.Count(file => file.LessonId == lesson.Id),
            });
    }
}
