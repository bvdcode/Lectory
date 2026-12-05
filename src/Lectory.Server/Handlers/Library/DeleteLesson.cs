// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using System.Data;

namespace Lectory.Server.Handlers.Library
{
    internal record DeleteLesson(Guid Id) : IRequest<LibraryWriteStatus>;

    internal class DeleteLessonHandler(LectoryDbContext db, IMediator mediator, ILogger<DeleteLessonHandler> logger)
        : IRequestHandler<DeleteLesson, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(DeleteLesson request, CancellationToken ct)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                MediaRemoval cleanup;
                await using (IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct))
                {
                    Lesson? lesson = await db.Lessons.FindAsync([request.Id], ct);
                    if (lesson is null)
                    {
                        return LibraryWriteStatus.Missing;
                    }
                    cleanup = await LessonRemoval.StageAsync(db, lesson.CourseId, [lesson], false, ct);
                    try
                    {
                        await db.SaveChangesAsync(ct);
                        await transaction.CommitAsync(ct);
                    }
                    catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException || exception.InnerException is PostgresException
                        { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.DeadlockDetected })
                    {
                        logger.LogInformation(exception, "Lesson {LessonId} changed during removal", request.Id);
                        db.ChangeTracker.Clear();
                        continue;
                    }
                }
                await mediator.Send(new CleanRemovedMedia(cleanup.Id), ct);
                return LibraryWriteStatus.Saved;
            }
            return LibraryWriteStatus.Changed;
        }
    }
}
