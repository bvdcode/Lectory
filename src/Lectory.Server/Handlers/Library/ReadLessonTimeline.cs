// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLessonTimeline(Guid Id) : IRequest<LessonTimeline?>;

    internal class ReadLessonTimelineHandler(LectoryDbContext db, LessonPreviews previews)
        : IRequestHandler<ReadLessonTimeline, LessonTimeline?>
    {
        public async Task<LessonTimeline?> Handle(ReadLessonTimeline request, CancellationToken ct)
        {
            string? path = await db.Lessons.Where(lesson => lesson.Id == request.Id)
                .Select(lesson => lesson.VideoPath).SingleOrDefaultAsync(ct);
            return path is null ? null : await previews.ReadTimelineAsync(path, ct);
        }
    }
}
