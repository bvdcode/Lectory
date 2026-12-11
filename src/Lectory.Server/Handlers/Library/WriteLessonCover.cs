// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record WriteLessonCover(Guid Id, IFormFile? File) : IRequest<LibraryWriteStatus>;

    internal class WriteLessonCoverHandler(LectoryDbContext db, LessonCoverStorage covers,
        ILogger<WriteLessonCoverHandler> logger) : IRequestHandler<WriteLessonCover, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(WriteLessonCover request, CancellationToken ct)
        {
            IQueryable<Lesson> lesson = db.Lessons.Where(item => item.Id == request.Id
                && item.QuizVersion == null && item.VideoPath != null);
            if (!await lesson.AnyAsync(ct))
            {
                return LibraryWriteStatus.Missing;
            }

            try
            {
                if (request.File is not IFormFile file)
                {
                    covers.Remove(request.Id);
                    return LibraryWriteStatus.Saved;
                }

                using Stream image = file.OpenReadStream();
                if (!await covers.StoreAsync(request.Id, image, file.Length, ct))
                {
                    return LibraryWriteStatus.InvalidInput;
                }

                if (!await lesson.AnyAsync(CancellationToken.None))
                {
                    covers.Remove(request.Id);
                    return LibraryWriteStatus.Missing;
                }
                return LibraryWriteStatus.Saved;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "Could not update the cover for lesson {LessonId}", request.Id);
                return LibraryWriteStatus.StorageUnavailable;
            }
        }
    }
}
