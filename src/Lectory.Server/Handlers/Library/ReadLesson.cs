// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLesson(Guid Id, bool IncludeVideoPath) : IRequest<LessonDto?>;

    internal class ReadLessonHandler(LectoryDbContext db, LessonCoverStorage covers) : IRequestHandler<ReadLesson, LessonDto?>
    {
        public async Task<LessonDto?> Handle(ReadLesson request, CancellationToken ct)
        {
            LessonDto? result = await db.Lessons.AsNoTracking().Where(lesson => lesson.Id == request.Id)
                .SelectDetails(db, request.IncludeVideoPath).SingleOrDefaultAsync(ct);
            if (result is { QuizVersion: null, IsText: false })
            {
                result.CoverVersion = covers.Revision(result.Id);
            }
            return result;
        }
    }
}
