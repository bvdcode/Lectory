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
    internal record SaveLesson(Guid? Id, LessonInput Input) : IRequest<LibraryWriteResult>;

    internal class SaveLessonHandler(LectoryDbContext db, MediaLibrary media, LessonPreviews previews, ILogger<SaveLessonHandler> logger)
        : IRequestHandler<SaveLesson, LibraryWriteResult>
    {
        public async Task<LibraryWriteResult> Handle(SaveLesson request, CancellationToken ct)
        {
            LessonInput input = request.Input;
            string title = input.Title.Trim();
            if (title.Length == 0 || title.Contains('\0') || input.Description?.Contains('\0') == true)
            {
                return new(LibraryWriteStatus.InvalidInput);
            }
            if (input.VideoPath is null)
            {
                return string.IsNullOrWhiteSpace(input.Description)
                    ? new(LibraryWriteStatus.InvalidInput)
                    : await SaveAsync(request, input, title, ct);
            }
            if (media.FindFile(input.VideoPath) is not MediaFile video)
            {
                return new(LibraryWriteStatus.InvalidInput);
            }
            if (video.ContentType == LessonMediaFormat.Audio.ContentType
                && await previews.ValidateMediaAsync(video.PhysicalPath, LessonMediaFormat.Audio, ct) is not VideoFileStatus.Valid)
            {
                return new(LibraryWriteStatus.InvalidInput);
            }

            if (!RemovedMediaFiles.ManagedVideo(input.VideoPath, out _))
            {
                return await SaveAsync(request, input, title, ct);
            }

            try
            {
                using FileStream reference = new(video.PhysicalPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                return media.FindFile(input.VideoPath) is null ? new(LibraryWriteStatus.Changed) : await SaveAsync(request, input, title, ct);
            }
            catch (IOException exception)
            {
                logger.LogInformation(exception, "Managed video changed while saving a lesson");
                return new(LibraryWriteStatus.Changed);
            }
        }

        private async Task<LibraryWriteResult> SaveAsync(SaveLesson request, LessonInput input, string title, CancellationToken ct)
        {
            if (!await db.Courses.AnyAsync(course => course.Id == input.CourseId, ct))
            {
                return new(LibraryWriteStatus.Missing);
            }

            Lesson? lesson = request.Id is Guid id
                ? await db.Lessons.FindAsync([id], ct)
                : new Lesson();
            if (lesson is null)
            {
                return new(LibraryWriteStatus.Missing);
            }

            if (lesson.QuizVersion is not null || (lesson.VideoPath is not null && input.VideoPath is null))
            {
                return new(LibraryWriteStatus.InvalidInput);
            }

            if (lesson.CourseId != input.CourseId) { lesson.BlockId = null; }
            lesson.CourseId = input.CourseId;
            lesson.Title = title;
            lesson.Description = input.Description?.Trim();
            lesson.HasSensitiveContent = input.HasSensitiveContent ?? lesson.HasSensitiveContent;
            lesson.VideoPath = input.VideoPath;

            if (request.Id is null)
            {
                db.Lessons.Add(lesson);
            }

            try
            {
                await db.SaveChangesAsync(ct);
                return new(LibraryWriteStatus.Saved, lesson.Id);
            }
            catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException
                || exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            {
                logger.LogInformation("The lesson or course was removed while saving lesson {LessonId}", request.Id);
                return new(LibraryWriteStatus.Missing);
            }
        }
    }
}
