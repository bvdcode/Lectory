// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record DeleteLessonAttachment(Guid LessonId, Guid Id) : IRequest<LibraryWriteStatus>;

    internal class DeleteLessonAttachmentHandler(
        LectoryDbContext db, LessonAttachmentStorage storage, ILogger<DeleteLessonAttachmentHandler> logger)
        : IRequestHandler<DeleteLessonAttachment, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(DeleteLessonAttachment request, CancellationToken ct)
        {
            LessonAttachment? file = await db.LessonAttachments
                .SingleOrDefaultAsync(item => item.LessonId == request.LessonId && item.Id == request.Id, ct);
            if (file is null)
            {
                return LibraryWriteStatus.Missing;
            }

            db.LessonAttachments.Remove(file);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                logger.LogInformation(exception, "Attachment {AttachmentId} was already deleted", request.Id);
            }
            storage.Delete(file.LessonId, file.StorageId);
            return LibraryWriteStatus.Saved;
        }
    }
}
