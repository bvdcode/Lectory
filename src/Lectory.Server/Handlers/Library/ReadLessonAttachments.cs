// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLessonAttachments(Guid LessonId) : IRequest<LessonAttachmentDto[]?>;

    internal class ReadLessonAttachmentsHandler(LectoryDbContext db)
        : IRequestHandler<ReadLessonAttachments, LessonAttachmentDto[]?>
    {
        public async Task<LessonAttachmentDto[]?> Handle(ReadLessonAttachments request, CancellationToken ct)
        {
            if (!await db.Lessons.AnyAsync(lesson => lesson.Id == request.LessonId, ct))
            {
                return null;
            }

            return await db.LessonAttachments.AsNoTracking()
                .Where(file => file.LessonId == request.LessonId)
                .OrderBy(file => file.Name).ThenBy(file => file.Id)
                .Select(file => new LessonAttachmentDto
                {
                    Id = file.Id,
                    Name = file.Name,
                    SizeBytes = file.SizeBytes,
                })
                .ToArrayAsync(ct);
        }
    }
}
