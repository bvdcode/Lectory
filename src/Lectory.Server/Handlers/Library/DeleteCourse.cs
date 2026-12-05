// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lectory.Server.Handlers.Library
{
    internal record DeleteCourse(Guid Id) : IRequest<LibraryWriteStatus>;

    internal class DeleteCourseHandler(LectoryDbContext db, CourseCoverStorage covers, ILogger<DeleteCourseHandler> logger)
        : IRequestHandler<DeleteCourse, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(DeleteCourse request, CancellationToken ct)
        {
            Course? course = await db.Courses.FindAsync([request.Id], ct);
            if (course is null)
            {
                return LibraryWriteStatus.Missing;
            }

            if (await db.Lessons.AnyAsync(l => l.CourseId == course.Id, ct)) { return LibraryWriteStatus.CourseNotEmpty; }
            db.CourseBlocks.RemoveRange(await db.CourseBlocks.Where(b => b.CourseId == course.Id).ToArrayAsync(ct));
            db.CourseExportClaims.RemoveRange(await db.CourseExportClaims.Where(c => c.CourseId == course.Id).ToArrayAsync(ct));
            db.Courses.Remove(course);
            try
            {
                await db.SaveChangesAsync(ct);
                covers.Delete(course.Id, course.CoverVersion);
                return LibraryWriteStatus.Saved;
            }
            catch (DbUpdateConcurrencyException)
            {
                logger.LogInformation("Course {CourseId} changed while it was being deleted", request.Id);
                return LibraryWriteStatus.Changed;
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation })
            {
                logger.LogInformation("Course {CourseId} still contains lessons", request.Id);
                return LibraryWriteStatus.CourseNotEmpty;
            }
        }
    }
}
