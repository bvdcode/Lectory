// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadQuizPackage(Guid Id, Guid Version) : IRequest<string?>;
    internal class ReadQuizPackageHandler(LectoryDbContext db, QuizPackages packages) : IRequestHandler<ReadQuizPackage,string?>
    {
        public async Task<string?> Handle(ReadQuizPackage request, CancellationToken ct)
        {
            Guid? course = await db.Lessons.Where(l => l.Id == request.Id && l.QuizVersion == request.Version)
                .Select(l => (Guid?)l.CourseId).SingleOrDefaultAsync(ct);
            return course is Guid id ? packages.PathFor(id,request.Id,request.Version) : null;
        }
    }
}
