// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Study
{
    internal record ReadStudyProgress(Guid UserId) : IRequest<LessonProgressDto[]>;
    internal class ReadStudyProgressHandler(LectoryDbContext db) : IRequestHandler<ReadStudyProgress, LessonProgressDto[]>
    {
        public Task<LessonProgressDto[]> Handle(ReadStudyProgress request, CancellationToken ct)
            => db.LessonPlaybacks.Where(p => p.UserId == request.UserId && p.VideoPath == p.Lesson.VideoPath && p.Percent > 0)
                .Select(p => new LessonProgressDto(p.LessonId, p.Lesson.CourseId, p.Percent)).ToArrayAsync(ct);
    }
}
