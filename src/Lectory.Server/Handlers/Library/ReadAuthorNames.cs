// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadAuthorNames : IRequest<string[]>;

    internal class ReadAuthorNamesHandler(LectoryDbContext db) : IRequestHandler<ReadAuthorNames, string[]>
    {
        public Task<string[]> Handle(ReadAuthorNames request, CancellationToken ct)
        {
            return db.CourseAuthors.OrderBy(author => author.Name)
                .Select(author => author.Name).ToArrayAsync(ct);
        }
    }
}
