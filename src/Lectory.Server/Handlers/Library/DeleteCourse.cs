// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services.Transfers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using System.Data;

namespace Lectory.Server.Handlers.Library
{
    internal record DeleteCourse(Guid Id, bool IncludeLessons) : IRequest<LibraryWriteStatus>;

    internal class DeleteCourseHandler(LectoryDbContext db, TransferJobStore imports, IMediator mediator,
        ILogger<DeleteCourseHandler> logger) : IRequestHandler<DeleteCourse, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(DeleteCourse request, CancellationToken ct)
        {
            MediaRemoval cleanup;
            await using (IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct))
            {
                Course? course = await db.Courses.FindAsync([request.Id], ct);
                if (course is null)
                {
                    return LibraryWriteStatus.Missing;
                }
                if ((await imports.ReadProgressAsync(course.Id, ct))?.Phase == TransferPhase.Copying)
                {
                    return LibraryWriteStatus.Changed;
                }
                if (!request.IncludeLessons && await db.Lessons.AnyAsync(l => l.CourseId == course.Id, ct))
                {
                    return LibraryWriteStatus.CourseNotEmpty;
                }
                Lesson[] lessons = await db.Lessons.Where(l => l.CourseId == course.Id).ToArrayAsync(ct);
                cleanup = await LessonRemoval.StageAsync(db, course.Id, lessons, true, ct);
                db.CourseBlocks.RemoveRange(await db.CourseBlocks.Where(b => b.CourseId == course.Id).ToArrayAsync(ct));
                db.CourseExportClaims.RemoveRange(await db.CourseExportClaims.Where(c => c.CourseId == course.Id).ToArrayAsync(ct));
                db.CourseFavorites.RemoveRange(await db.CourseFavorites.Where(item => item.CourseId == course.Id).ToArrayAsync(ct));
                db.Courses.Remove(course);
                try
                {
                    await db.SaveChangesAsync(ct);
                    await transaction.CommitAsync(ct);
                }
                catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException || exception.InnerException is PostgresException
                    { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.DeadlockDetected })
                {
                    logger.LogInformation(exception, "Course {CourseId} changed during removal", request.Id);
                    return LibraryWriteStatus.Changed;
                }
            }

            await mediator.Send(new CleanRemovedMedia(cleanup.Id), ct);
            return LibraryWriteStatus.Saved;
        }
    }
}
