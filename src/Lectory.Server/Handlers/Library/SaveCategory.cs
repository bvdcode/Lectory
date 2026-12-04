// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Requests;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record SaveCategory(Guid? Id, CategoryInput Input) : IRequest<LibraryWriteResult>;

    internal class SaveCategoryHandler(LectoryDbContext db, ILogger<SaveCategoryHandler> logger)
        : IRequestHandler<SaveCategory, LibraryWriteResult>
    {
        public async Task<LibraryWriteResult> Handle(SaveCategory request, CancellationToken ct)
        {
            string title = request.Input.Title.Trim();
            if (title.Contains('\0') || request.Input.Description?.Contains('\0') == true)
            {
                return new(LibraryWriteStatus.InvalidInput);
            }

            Category? category = request.Id is Guid id
                ? await db.Categories.FindAsync([id], ct)
                : new Category();
            if (category is null)
            {
                return new(LibraryWriteStatus.Missing);
            }

            category.Title = title;
            category.Description = request.Input.Description?.Trim();
            if (request.Id is null)
            {
                db.Categories.Add(category);
            }

            try
            {
                await db.SaveChangesAsync(ct);
                return new(LibraryWriteStatus.Saved, category.Id);
            }
            catch (DbUpdateConcurrencyException)
            {
                logger.LogInformation("Category {CategoryId} was removed while being edited", request.Id);
                return new(LibraryWriteStatus.Missing);
            }
        }
    }
}
