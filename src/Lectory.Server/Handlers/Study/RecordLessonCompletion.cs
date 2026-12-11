// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Hubs;
using Lectory.Server.Models;
using Lectory.Server.Models.Dto;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lectory.Server.Handlers.Study
{
    internal record RecordLessonCompletion(Guid User, Guid Lesson, Guid Course, Guid Version) : IRequest<LibraryWriteStatus>;

    internal class RecordLessonCompletionHandler(LectoryDbContext db, IHubContext<StudyHub> hub,
        ILogger<RecordLessonCompletionHandler> logger) : IRequestHandler<RecordLessonCompletion, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(RecordLessonCompletion request, CancellationToken ct)
        {
            if (await db.LessonCompletions.AnyAsync(entry => entry.UserId == request.User
                && entry.LessonId == request.Lesson && entry.Version == request.Version, ct))
            {
                return LibraryWriteStatus.Saved;
            }

            LessonCompletion completion = new() { UserId = request.User, LessonId = request.Lesson, Version = request.Version };
            db.LessonCompletions.Add(completion);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                logger.LogInformation(exception, "Lesson {LessonId} completed concurrently", request.Lesson);
                return LibraryWriteStatus.Saved;
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            {
                logger.LogInformation(exception, "Lesson {LessonId} removed during completion", request.Lesson);
                return LibraryWriteStatus.Missing;
            }
            await hub.Clients.User(request.User.ToString()).SendAsync("ProgressChanged",
                new LessonProgressDto(request.Lesson, request.Course, 100, completion.UpdatedAt), ct);
            return LibraryWriteStatus.Saved;
        }
    }
}
