// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Requests;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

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
            if (!CourseClassification.IsValid(input.Category, input.Tags) || title.Length == 0 || title.Contains('\0') || input.Description?.Contains('\0') == true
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

            CourseClassification.Apply(course, input.Category ?? course.Category, input.Tags ?? course.Tags);
            course.Title = title;
            course.Description = input.Description?.Trim();
            course.HasSensitiveContent = input.HasSensitiveContent ?? course.HasSensitiveContent;
            await CourseAuthorChanges.ApplyAsync(db, course, input.AuthorName, ct);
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
                await CourseAuthorChanges.SaveAsync(db, course, logger, ct);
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
    }
}
