// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadCourseFavorites(Guid UserId) : IRequest<Guid[]>;

    internal class ReadCourseFavoritesHandler(LectoryDbContext db) : IRequestHandler<ReadCourseFavorites, Guid[]>
    {
        public Task<Guid[]> Handle(ReadCourseFavorites request, CancellationToken ct) => db.CourseFavorites
            .Where(favorite => favorite.UserId == request.UserId)
            .OrderBy(favorite => favorite.CourseId)
            .Select(favorite => favorite.CourseId)
            .ToArrayAsync(ct);
    }
}
