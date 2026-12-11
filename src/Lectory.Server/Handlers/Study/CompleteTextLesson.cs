// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Study
{
    internal record CompleteTextLesson(Guid User, Guid Lesson) : IRequest<LibraryWriteStatus>;

    internal class CompleteTextLessonHandler(LectoryDbContext db, IMediator mediator)
        : IRequestHandler<CompleteTextLesson, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(CompleteTextLesson request, CancellationToken ct)
        {
            Guid? course = await db.Lessons.Where(item => item.Id == request.Lesson && item.VideoPath == null && item.QuizVersion == null)
                .Select(item => (Guid?)item.CourseId).SingleOrDefaultAsync(ct);
            return course is Guid id
                ? await mediator.Send(new RecordLessonCompletion(request.User, request.Lesson, id, request.Lesson), ct)
                : LibraryWriteStatus.Missing;
        }
    }
}
