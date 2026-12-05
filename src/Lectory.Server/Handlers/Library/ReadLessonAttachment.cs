// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLessonAttachment(Guid LessonId, Guid Id, bool PreviewPdf = false) : IRequest<LessonAttachmentDownload?>;

    internal class ReadLessonAttachmentHandler(LectoryDbContext db, LessonAttachmentStorage storage)
        : IRequestHandler<ReadLessonAttachment, LessonAttachmentDownload?>
    {
        public async Task<LessonAttachmentDownload?> Handle(ReadLessonAttachment request, CancellationToken ct)
        {
            LessonAttachment? file = await db.LessonAttachments.AsNoTracking()
                .SingleOrDefaultAsync(file => file.LessonId == request.LessonId && file.Id == request.Id, ct);

            if (file is null || (request.PreviewPdf && !string.Equals(Path.GetExtension(file.Name), ".pdf", StringComparison.OrdinalIgnoreCase))
                || storage.Open(file.LessonId, file.StorageId) is not FileStream stream)
            {
                return null;
            }

            if (!request.PreviewPdf)
            {
                return new LessonAttachmentDownload(file.Name, stream);
            }

            bool isPdf = false;
            try
            {
                byte[] header = new byte["%PDF-"u8.Length];
                int read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken: ct);
                stream.Position = 0;
                isPdf = read == header.Length && header.AsSpan().SequenceEqual("%PDF-"u8);
                return isPdf ? new LessonAttachmentDownload(file.Name, stream) : null;
            }
            finally
            {
                if (!isPdf)
                {
                    await stream.DisposeAsync();
                }
            }
        }
    }
}
