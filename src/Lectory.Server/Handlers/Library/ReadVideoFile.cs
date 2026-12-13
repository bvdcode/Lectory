// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadVideoFile(Guid LessonId) : IRequest<LessonMediaReadResult>;

    internal class ReadVideoFileHandler(LectoryDbContext db, MediaLibrary media) : IRequestHandler<ReadVideoFile, LessonMediaReadResult>
    {
        public async Task<LessonMediaReadResult> Handle(ReadVideoFile request, CancellationToken ct)
        {
            var lesson = await db.Lessons.Where(lesson => lesson.Id == request.LessonId)
                .Select(lesson => new { lesson.VideoPath }).SingleOrDefaultAsync(ct);
            if (lesson is null)
            {
                return new(LessonMediaReadStatus.LessonMissing);
            }
            if (lesson.VideoPath is not string path)
            {
                return new(LessonMediaReadStatus.MediaNotAttached);
            }
            return media.FindFile(path) is MediaFile file
                ? new(LessonMediaReadStatus.Available, file)
                : new(LessonMediaReadStatus.MediaFileUnavailable);
        }
    }
}
