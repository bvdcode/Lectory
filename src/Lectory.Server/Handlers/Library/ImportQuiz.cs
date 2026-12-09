// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Text.Json;
using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Quiz;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lectory.Server.Handlers.Library
{
    internal record ImportQuiz(Guid Course, Guid? Lesson, Guid? Previous, IFormFile File, IFormFile[] Assets, bool? HasSensitiveContent)
        : IRequest<LibraryWriteResult>;
    internal class ImportQuizHandler(LectoryDbContext db, QuizPackages packages, ILogger<ImportQuizHandler> logger)
        : IRequestHandler<ImportQuiz, LibraryWriteResult>
    {
        public async Task<LibraryWriteResult> Handle(ImportQuiz request, CancellationToken ct)
        {
            if (!await db.Courses.AnyAsync(c => c.Id == request.Course, ct)) { return new(LibraryWriteStatus.Missing); }
            Lesson? lesson = request.Lesson is Guid id ? await db.Lessons.FindAsync([id], ct) : new Lesson();
            if (lesson is null || (request.Lesson.HasValue && (lesson.CourseId != request.Course || lesson.QuizVersion is null)))
            { return new(LibraryWriteStatus.Missing); }
            if (lesson.QuizVersion != request.Previous) { return new(LibraryWriteStatus.Changed); }
            if (!request.Lesson.HasValue) { db.Lessons.Add(lesson); }
            Guid revision = Guid.NewGuid();
            bool saved = false;
            try
            {
                QuizDocument quiz = await packages.ImportAsync(request.Course, lesson.Id, revision, request.File, request.Assets, ct);
                lesson.CourseId = request.Course;
                lesson.Title = quiz.Title.Trim();
                lesson.HasSensitiveContent = request.HasSensitiveContent ?? lesson.HasSensitiveContent;
                lesson.QuizVersion = revision;
                await db.SaveChangesAsync(ct);
                saved = true;
                if (request.Previous is Guid previous) { packages.Remove(request.Course, lesson.Id, previous); }
                return new(LibraryWriteStatus.Saved, lesson.Id);
            }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException or JsonException)
            { logger.LogInformation(e, "Invalid quiz package"); return new(LibraryWriteStatus.InvalidInput); }
            catch (DbUpdateException e) when (e is DbUpdateConcurrencyException || e.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            { logger.LogInformation(e, "Course or quiz changed during import"); return new(LibraryWriteStatus.Changed); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { logger.LogWarning(e, "Cannot store the quiz package"); return new(LibraryWriteStatus.StorageUnavailable); }
            finally { if (!saved) { packages.Remove(request.Course, lesson.Id, revision); } }
        }
    }
}
