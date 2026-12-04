// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadCategory(Guid Id) : IRequest<CategoryShelfDto?>;

    internal class ReadCategoryHandler(LectoryDbContext db) : IRequestHandler<ReadCategory, CategoryShelfDto?>
    {
        public Task<CategoryShelfDto?> Handle(ReadCategory request, CancellationToken ct)
        {
            return db.Categories.AsNoTracking().Where(category => category.Id == request.Id)
                .Select(category => new CategoryShelfDto(
                    new CategoryDto
                    {
                        Id = category.Id,
                        Title = category.Title,
                        Description = category.Description,
                        LessonCount = category.Lessons.Count,
                    },
                    category.Lessons.OrderBy(lesson => lesson.Title).ThenBy(lesson => lesson.Id)
                        .Select(lesson => new LessonDto
                        {
                            Id = lesson.Id,
                            CategoryId = category.Id,
                            CategoryTitle = category.Title,
                            Title = lesson.Title,
                            Description = lesson.Description,
                        }).ToArray())).SingleOrDefaultAsync(ct);
        }
    }
}
