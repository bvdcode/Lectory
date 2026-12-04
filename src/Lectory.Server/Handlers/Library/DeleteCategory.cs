// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lectory.Server.Handlers.Library
{
    internal record DeleteCategory(Guid Id) : IRequest<LibraryWriteStatus>;

    internal class DeleteCategoryHandler(LectoryDbContext db, ILogger<DeleteCategoryHandler> logger)
        : IRequestHandler<DeleteCategory, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(DeleteCategory request, CancellationToken ct)
        {
            Category? category = await db.Categories.FindAsync([request.Id], ct);
            if (category is null)
            {
                return LibraryWriteStatus.Missing;
            }

            db.Categories.Remove(category);
            try
            {
                await db.SaveChangesAsync(ct);
                return LibraryWriteStatus.Saved;
            }
            catch (DbUpdateConcurrencyException)
            {
                logger.LogInformation("Category {CategoryId} was already removed", request.Id);
                return LibraryWriteStatus.Missing;
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation })
            {
                logger.LogInformation("Category {CategoryId} still contains lessons", request.Id);
                return LibraryWriteStatus.CategoryNotEmpty;
            }
        }
    }
}
