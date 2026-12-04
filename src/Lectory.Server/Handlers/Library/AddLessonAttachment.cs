// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lectory.Server.Handlers.Library
{
    internal record AddLessonAttachment(Guid LessonId, Guid Id, IFormFile File) : IRequest<LibraryWriteStatus>;

    internal class AddLessonAttachmentHandler(
        LectoryDbContext db, LessonAttachmentStorage storage, ILogger<AddLessonAttachmentHandler> logger)
        : IRequestHandler<AddLessonAttachment, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(AddLessonAttachment request, CancellationToken ct)
        {
            string name = request.File.FileName.Trim();
            long size = request.File.Length;
            if (request.Id == Guid.Empty || size is <= 0 or > LessonAttachmentStorage.MaxFileBytes ||
                name is "" or "." or ".." || name.Length > LessonAttachment.MaxNameLength ||
                name.IndexOfAny(['/', '\\', ':']) >= 0 || name.Any(char.IsControl))
            {
                return LibraryWriteStatus.InvalidInput;
            }

            if (await FindAsync(request.Id, ct) is LessonAttachment existing)
            {
                return MatchUpload(existing, request.LessonId, name, size);
            }
            if (!await db.Lessons.AnyAsync(lesson => lesson.Id == request.LessonId, ct))
            {
                return LibraryWriteStatus.Missing;
            }

            LessonAttachment attachment = new(request.Id)
            {
                LessonId = request.LessonId,
                StorageId = Guid.CreateVersion7(),
                Name = name,
                SizeBytes = size,
            };
            try
            {
                await storage.WriteAsync(attachment.LessonId, attachment.StorageId, request.File, ct);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "Could not store attachment {AttachmentId}", request.Id);
                return LibraryWriteStatus.StorageUnavailable;
            }
            db.LessonAttachments.Add(attachment);
            try
            {
                await db.SaveChangesAsync(ct);
                return LibraryWriteStatus.Saved;
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation })
            {
                logger.LogInformation(exception, "Lesson or attachment changed during upload of {AttachmentId}", request.Id);
                storage.Delete(attachment.LessonId, attachment.StorageId);
                if (await FindAsync(request.Id, ct) is LessonAttachment saved)
                {
                    return MatchUpload(saved, request.LessonId, name, size);
                }

                return LibraryWriteStatus.Missing;
            }
        }

        private Task<LessonAttachment?> FindAsync(Guid id, CancellationToken ct) =>
            db.LessonAttachments.AsNoTracking().SingleOrDefaultAsync(file => file.Id == id, ct);

        private static LibraryWriteStatus MatchUpload(LessonAttachment file, Guid lesson, string name, long size)
            => file.LessonId == lesson && file.Name == name && file.SizeBytes == size
                ? LibraryWriteStatus.Saved
                : LibraryWriteStatus.Changed;
    }
}
