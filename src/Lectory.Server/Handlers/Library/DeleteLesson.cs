// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Lectory.Server.Models;
using Lectory.Server.Services;

namespace Lectory.Server.Handlers.Library
{
    internal record DeleteLesson(Guid Id) : IRequest<LibraryWriteStatus>;

    internal class DeleteLessonHandler(LectoryDbContext db, QuizPackages packages,
        LessonAttachmentStorage storage, ILogger<DeleteLessonHandler> logger)
        : IRequestHandler<DeleteLesson, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(DeleteLesson request, CancellationToken ct)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                Lesson? lesson = await db.Lessons.FindAsync([request.Id], ct);
                if (lesson is null)
                {
                    return LibraryWriteStatus.Missing;
                }

                db.LessonPlaybacks.RemoveRange(await db.LessonPlaybacks.Where(p => p.LessonId == lesson.Id).ToArrayAsync(ct));
                db.LessonNotes.RemoveRange(await db.LessonNotes.Where(n => n.LessonId == lesson.Id).ToArrayAsync(ct));
                db.QuizPasses.RemoveRange(await db.QuizPasses.Where(p => p.LessonId == lesson.Id).ToArrayAsync(ct));
                LessonAttachment[] attachments = await db.LessonAttachments.Where(file => file.LessonId == lesson.Id).ToArrayAsync(ct);
                db.LessonAttachments.RemoveRange(attachments);
                db.LessonSubtitleSegments.RemoveRange(await db.LessonSubtitleSegments
                    .Where(segment => segment.LessonId == lesson.Id).ToArrayAsync(ct));
                db.Lessons.Remove(lesson);
                try
                {
                    await db.SaveChangesAsync(ct);
                    if (lesson.QuizVersion is Guid version) { packages.Remove(lesson.CourseId,lesson.Id,version); }
                    foreach (LessonAttachment attachment in attachments)
                    {
                        storage.Delete(lesson.Id, attachment.StorageId);
                    }
                    return LibraryWriteStatus.Saved;
                }
                catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException ||
                    exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
                {
                    logger.LogInformation(exception, "Lesson {LessonId} changed during removal", request.Id);
                    db.ChangeTracker.Clear();
                }
            }
            return LibraryWriteStatus.Changed;
        }
    }
}
