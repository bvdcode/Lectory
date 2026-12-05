// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadCatalogIndex : IRequest<CatalogEntryDto[]>;

    internal class ReadCatalogIndexHandler(LectoryDbContext db) : IRequestHandler<ReadCatalogIndex, CatalogEntryDto[]>
    {
        public Task<CatalogEntryDto[]> Handle(ReadCatalogIndex request, CancellationToken ct)
            => db.Courses.AsNoTracking().Select(course => new CatalogEntryDto
            {
                Id = course.Id, CreatedAt = course.CreatedAt, UpdatedAt = course.UpdatedAt, Title = course.Title,
                AuthorName = course.Author == null ? null : course.Author.Name, Category = course.Category,
                Tags = course.Tags, LessonCount = course.Lessons.Count,
            }).ToArrayAsync(ct);
    }
}
