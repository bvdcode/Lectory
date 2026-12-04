// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadCourseCover(Guid Id) : IRequest<MediaFile?>;

    internal class ReadCourseCoverHandler(LectoryDbContext db, CourseCoverStorage covers)
        : IRequestHandler<ReadCourseCover, MediaFile?>
    {
        public async Task<MediaFile?> Handle(ReadCourseCover request, CancellationToken ct)
        {
            string? version = await db.Courses.Where(course => course.Id == request.Id)
                .Select(course => course.CoverVersion).SingleOrDefaultAsync(ct);
            return covers.Read(request.Id, version);
        }
    }
}
