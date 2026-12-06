// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lectory.Server.Handlers.Library
{
    internal record SetCourseFavorite(Guid UserId, Guid CourseId, bool Saved) : IRequest<LibraryWriteStatus>;

    internal class SetCourseFavoriteHandler(LectoryDbContext db, ILogger<SetCourseFavoriteHandler> logger)
        : IRequestHandler<SetCourseFavorite, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(SetCourseFavorite request, CancellationToken ct)
        {
            CourseFavorite? favorite = await db.CourseFavorites.SingleOrDefaultAsync(item =>
                item.UserId == request.UserId && item.CourseId == request.CourseId, ct);
            if (request.Saved == (favorite is not null))
            {
                return LibraryWriteStatus.Saved;
            }

            if (favorite is null)
            {
                db.CourseFavorites.Add(new() { UserId = request.UserId, CourseId = request.CourseId });
            }
            else
            {
                db.CourseFavorites.Remove(favorite);
            }

            try
            {
                await db.SaveChangesAsync(ct);
                return LibraryWriteStatus.Saved;
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            {
                logger.LogDebug(exception, "Course {CourseId} was unavailable when added to favorites", request.CourseId);
                return LibraryWriteStatus.Missing;
            }
            catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException
                || exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                logger.LogDebug(exception, "Course favorite {CourseId} was already updated", request.CourseId);
                return LibraryWriteStatus.Saved;
            }
        }
    }
}
