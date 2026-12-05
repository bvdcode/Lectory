// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;
using System.Net.Mime;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLessonAttachment(Guid LessonId, Guid Id, bool Preview = false) : IRequest<LessonAttachmentDownload?>;

    internal class ReadLessonAttachmentHandler(LectoryDbContext db, LessonAttachmentStorage storage)
        : IRequestHandler<ReadLessonAttachment, LessonAttachmentDownload?>
    {
        public async Task<LessonAttachmentDownload?> Handle(ReadLessonAttachment request, CancellationToken ct)
        {
            LessonAttachment? file = await db.LessonAttachments.AsNoTracking()
                .SingleOrDefaultAsync(file => file.LessonId == request.LessonId && file.Id == request.Id, ct);

            if (file is null)
            {
                return null;
            }

            string? contentType = request.Preview
                ? AttachmentPreview.ContentType(file.Name)
                : MediaTypeNames.Application.Octet;
            if (contentType is null || storage.Open(file.LessonId, file.StorageId) is not FileStream stream)
            {
                return null;
            }

            if (contentType != MediaTypeNames.Application.Pdf)
            {
                return new LessonAttachmentDownload(file.Name, stream, contentType);
            }

            bool isPdf = false;
            try
            {
                byte[] header = new byte["%PDF-"u8.Length];
                int read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken: ct);
                stream.Position = 0;
                isPdf = read == header.Length && header.AsSpan().SequenceEqual("%PDF-"u8);
                return isPdf ? new LessonAttachmentDownload(file.Name, stream, contentType) : null;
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
