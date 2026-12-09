// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLesson(Guid Id, bool IncludeVideoPath) : IRequest<LessonDto?>;

    internal class ReadLessonHandler(LectoryDbContext db) : IRequestHandler<ReadLesson, LessonDto?>
    {
        public Task<LessonDto?> Handle(ReadLesson request, CancellationToken ct)
        {
            return db.Lessons.AsNoTracking().Where(lesson => lesson.Id == request.Id)
                .Select(lesson => new LessonDto
                {
                    Id = lesson.Id,
                    CourseId = lesson.CourseId,
                    CourseTitle = lesson.Course.Title,
                    CourseHasSensitiveContent = lesson.Course.HasSensitiveContent,
                    HasSensitiveContent = lesson.HasSensitiveContent,
                    Title = lesson.Title,
                    QuizVersion = lesson.QuizVersion,
                    BlockId = lesson.BlockId,
                    UpdatedAtVersion = lesson.UpdatedAt,
                    Description = lesson.Description,
                    VideoPath = request.IncludeVideoPath ? lesson.VideoPath : null,
                    AttachmentCount = db.LessonAttachments.Count(file => file.LessonId == lesson.Id),
                }).SingleOrDefaultAsync(ct);
        }
    }
}
