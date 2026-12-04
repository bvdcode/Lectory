// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadVideoFile(Guid LessonId) : IRequest<VideoFile?>;

    internal class ReadVideoFileHandler(LectoryDbContext db, MediaLibrary media) : IRequestHandler<ReadVideoFile, VideoFile?>
    {
        public async Task<VideoFile?> Handle(ReadVideoFile request, CancellationToken ct)
        {
            string? path = await db.Lessons.Where(lesson => lesson.Id == request.LessonId)
                .Select(lesson => lesson.VideoPath).SingleOrDefaultAsync(ct);

            return path is null ? null : media.FindFile(path);
        }
    }
}
