// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Study
{
    internal record ReadStudyProgress(Guid UserId) : IRequest<LessonProgressDto[]>;
    internal class ReadStudyProgressHandler(LectoryDbContext db) : IRequestHandler<ReadStudyProgress, LessonProgressDto[]>
    {
        public Task<LessonProgressDto[]> Handle(ReadStudyProgress request, CancellationToken ct)
            => db.LessonPlaybacks.Where(p => p.UserId == request.UserId && p.Percent > 0 &&
                    (p.VideoPath == p.Lesson.VideoPath || (p.VideoPath == ReadingTimeline.Path
                        && p.Lesson.VideoPath == null && p.Lesson.QuizVersion == null
                        && !db.LessonCompletions.Any(completion => completion.UserId == request.UserId
                            && completion.LessonId == p.LessonId && completion.Version == p.LessonId))))
                .Select(p => new { p.LessonId, p.Lesson.CourseId, p.Percent, p.UpdatedAt })
                .Concat(db.LessonCompletions.Where(p => p.UserId == request.UserId &&
                    (p.Version == p.Lesson.QuizVersion || (p.Lesson.QuizVersion == null && p.Lesson.VideoPath == null && p.Version == p.LessonId)))
                    .Select(p => new { p.LessonId, p.Lesson.CourseId, Percent=100, p.UpdatedAt }))
                .Select(p=>new LessonProgressDto(p.LessonId,p.CourseId,p.Percent,p.UpdatedAt)).ToArrayAsync(ct);
    }
}
