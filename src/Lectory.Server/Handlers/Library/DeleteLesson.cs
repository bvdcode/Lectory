// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record DeleteLesson(Guid Id) : IRequest<bool>;

    internal class DeleteLessonHandler(LectoryDbContext db, ILogger<DeleteLessonHandler> logger) : IRequestHandler<DeleteLesson, bool>
    {
        public async Task<bool> Handle(DeleteLesson request, CancellationToken ct)
        {
            Lesson? lesson = await db.Lessons.FindAsync([request.Id], ct);
            if (lesson is null)
            {
                return false;
            }

            db.Lessons.Remove(lesson);
            try
            {
                await db.SaveChangesAsync(ct);
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                logger.LogInformation("Lesson {LessonId} was already removed", request.Id);
                return false;
            }
        }
    }
}
