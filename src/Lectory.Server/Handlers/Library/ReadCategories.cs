// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadCategories : IRequest<CategoryDto[]>;

    internal class ReadCategoriesHandler(LectoryDbContext db) : IRequestHandler<ReadCategories, CategoryDto[]>
    {
        public Task<CategoryDto[]> Handle(ReadCategories request, CancellationToken ct)
        {
            return db.Categories.AsNoTracking().OrderBy(category => category.Title).ThenBy(category => category.Id)
                .Select(category => new CategoryDto
                {
                    Id = category.Id,
                    Title = category.Title,
                    Description = category.Description,
                    LessonCount = category.Lessons.Count,
                }).ToArrayAsync(ct);
        }
    }
}
