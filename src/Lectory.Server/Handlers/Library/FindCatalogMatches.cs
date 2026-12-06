// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record FindCatalogMatches(Guid UserId, string? Query) : IRequest<Guid[]>;

    internal class FindCatalogMatchesHandler(LectoryDbContext db) : IRequestHandler<FindCatalogMatches, Guid[]>
    {
        public Task<Guid[]> Handle(FindCatalogMatches request, CancellationToken ct)
            => LibrarySearchQuery.Create(request.Query) is LibrarySearchQuery search
                ? search.Courses(db).Select(course => course.Id)
                    .Union(search.Lessons(db).Select(lesson => lesson.CourseId))
                    .Union(search.Notes(db, request.UserId).Select(note => note.Lesson.CourseId))
                    .ToArrayAsync(ct)
                : Task.FromResult(Array.Empty<Guid>());
    }
}
