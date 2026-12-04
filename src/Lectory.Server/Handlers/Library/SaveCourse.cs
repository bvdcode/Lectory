// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Requests;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lectory.Server.Handlers.Library
{
    internal record SaveCourse(Guid? Id, CourseInput Input) : IRequest<LibraryWriteResult>;

    internal class SaveCourseHandler(LectoryDbContext db, CourseCoverStorage covers, ILogger<SaveCourseHandler> logger)
        : IRequestHandler<SaveCourse, LibraryWriteResult>
    {
        public async Task<LibraryWriteResult> Handle(SaveCourse request, CancellationToken ct)
        {
            CourseInput input = request.Input;
            string title = input.Title.Trim();
            if (title.Length == 0 || title.Contains('\0') || input.Description?.Contains('\0') == true
                || input.AuthorName?.Contains('\0') == true || (input.RemoveCover && input.CoverData is not null))
            {
                return new(LibraryWriteStatus.InvalidInput);
            }

            Course? course = request.Id is Guid id
                ? await db.Courses.FindAsync([id], ct)
                : new Course();
            if (course is null)
            {
                return new(LibraryWriteStatus.Missing);
            }

            course.Title = title;
            course.Description = input.Description?.Trim();
            await ApplyAuthorAsync(course, input.AuthorName, ct);
            if (request.Id is null)
            {
                db.Courses.Add(course);
            }

            string? previousCover = course.CoverVersion;
            string? uploadedCover = null;
            if (input.CoverData is string encoded)
            {
                try
                {
                    uploadedCover = await covers.StoreAsync(course.Id, encoded, ct);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    logger.LogWarning(exception, "Could not prepare storage for course {CourseId}", course.Id);
                    return new(LibraryWriteStatus.StorageUnavailable);
                }
                if (uploadedCover is null)
                {
                    return new(LibraryWriteStatus.InvalidInput);
                }
                course.CoverVersion = uploadedCover;
            }
            else if (input.RemoveCover)
            {
                course.CoverVersion = null;
            }

            try
            {
                await SaveWithAuthorAsync(course, ct);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                logger.LogInformation(exception, "Course {CourseId} changed while it was being edited", course.Id);
                covers.Delete(course.Id, uploadedCover);
                return new(LibraryWriteStatus.Changed);
            }

            if (previousCover != course.CoverVersion)
            {
                covers.Delete(course.Id, previousCover);
            }
            return new(LibraryWriteStatus.Saved, course.Id);
        }

        private async Task ApplyAuthorAsync(Course course, string? authorName, CancellationToken ct)
        {
            if (authorName is null)
            {
                return;
            }
            string name = authorName.Trim();
            if (name.Length == 0)
            {
                course.Author = null;
                course.AuthorId = null;
                return;
            }
            string normalized = name.ToUpperInvariant();
            CourseAuthor? author = await db.CourseAuthors.SingleOrDefaultAsync(item => item.NormalizedName == normalized, ct);
            if (author is null)
            {
                author = new CourseAuthor { Name = name, NormalizedName = normalized };
                db.CourseAuthors.Add(author);
            }
            course.Author = author;
            course.AuthorId = author.Id;
        }

        private async Task SaveWithAuthorAsync(Course course, CancellationToken ct)
        {
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException exception) when (course.Author is not null && exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: CourseAuthor.NameIndex })
            {
                CourseAuthor pending = course.Author;
                logger.LogDebug("Reusing concurrently created author for course {CourseId}", course.Id);
                db.Entry(pending).State = EntityState.Detached;
                CourseAuthor author = await db.CourseAuthors.SingleAsync(item => item.NormalizedName == pending.NormalizedName, ct);
                course.Author = author;
                course.AuthorId = author.Id;
                await db.SaveChangesAsync(ct);
            }
        }
    }
}
