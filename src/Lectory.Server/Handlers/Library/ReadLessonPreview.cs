// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLessonPreview(Guid Id, bool Poster) : IRequest<string?>;
    internal class ReadLessonPreviewHandler(LectoryDbContext db, LessonPreviews previews) : IRequestHandler<ReadLessonPreview,string?>
    {
        public async Task<string?> Handle(ReadLessonPreview request, CancellationToken ct)
        {
            string? path = await db.Lessons.Where(l => l.Id == request.Id).Select(l => l.VideoPath).SingleOrDefaultAsync(ct);
            return path is null ? null : await previews.PrepareAsync(path, request.Poster, ct);
        }
    }
}
