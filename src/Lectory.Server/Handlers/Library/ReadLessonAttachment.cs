// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLessonAttachment(Guid LessonId, Guid Id) : IRequest<LessonAttachmentDownload?>;

    internal class ReadLessonAttachmentHandler(LectoryDbContext db, LessonAttachmentStorage storage)
        : IRequestHandler<ReadLessonAttachment, LessonAttachmentDownload?>
    {
        public async Task<LessonAttachmentDownload?> Handle(ReadLessonAttachment request, CancellationToken ct)
        {
            LessonAttachment? file = await db.LessonAttachments.AsNoTracking()
                .SingleOrDefaultAsync(file => file.LessonId == request.LessonId && file.Id == request.Id, ct);

            return file is not null && storage.Open(file.LessonId, file.StorageId) is FileStream stream
                ? new LessonAttachmentDownload(file.Name, stream)
                : null;
        }
    }
}
