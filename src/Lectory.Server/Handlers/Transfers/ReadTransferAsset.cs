// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services.Transfers;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Transfers
{
    internal record ReadTransferAsset(Guid CourseId, TransferFileKind Kind, Guid Id) : IRequest<TransferAssetFile?>;

    internal class ReadTransferAssetHandler(LectoryDbContext db, TransferFiles files)
        : IRequestHandler<ReadTransferAsset, TransferAssetFile?>
    {
        public async Task<TransferAssetFile?> Handle(ReadTransferAsset request, CancellationToken ct)
        {
            switch (request.Kind)
            {
                case TransferFileKind.Cover:
                    string? version = await db.Courses.Where(course => course.Id == request.CourseId && course.Id == request.Id)
                        .Select(course => course.CoverVersion).SingleOrDefaultAsync(ct);
                    return files.Cover(request.CourseId, version);
                case TransferFileKind.Attachment:
                    LessonAttachment? attachment = await db.LessonAttachments.AsNoTracking()
                        .SingleOrDefaultAsync(item => item.Id == request.Id && item.Lesson.CourseId == request.CourseId, ct);
                    return attachment is null ? null : files.Attachment(attachment);
                case TransferFileKind.Video:
                case TransferFileKind.Quiz:
                case TransferFileKind.LessonCover:
                    var lesson = await db.Lessons.Where(item => item.Id == request.Id && item.CourseId == request.CourseId)
                        .Select(item => new { item.VideoPath, item.QuizVersion }).SingleOrDefaultAsync(ct);
                    if (lesson is null)
                    {
                        return null;
                    }

                    return request.Kind switch
                    {
                        TransferFileKind.Video => files.Video(request.Id, lesson.VideoPath),
                        TransferFileKind.Quiz when lesson.QuizVersion is Guid quiz => files.Quiz(request.CourseId, request.Id, quiz),
                        TransferFileKind.LessonCover when lesson.QuizVersion is null && lesson.VideoPath is not null => files.LessonCover(request.Id),
                        _ => null,
                    };
                default:
                    return null;
            }
        }
    }
}
