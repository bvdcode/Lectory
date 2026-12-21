// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Data;
using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Requests;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Microsoft.EntityFrameworkCore.Storage;

namespace Lectory.Server.Handlers.Library
{
    internal record TransferLessonVideo(Guid CourseId, Guid Id, long Size, string Extension, UploadOperation Operation,
        long Offset = 0, long? Length = null, Stream? Body = null, UploadLessonDetails? Details = null) : IRequest<UploadPosition>
    {
        public const int ChunkBytes = 8 * 1024 * 1024;
    }

    internal class TransferLessonVideoHandler(LectoryDbContext db, MediaLibrary media, LessonPreviews previews, ILogger<TransferLessonVideoHandler> logger)
        : IRequestHandler<TransferLessonVideo, UploadPosition>
    {
        public async Task<UploadPosition> Handle(TransferLessonVideo request, CancellationToken ct)
        {
            if (request.Id == Guid.Empty || request.Size <= 0
                || LessonMediaFormat.FromExtension("." + request.Extension) is not { } format)
            {
                return new(StatusCodes.Status400BadRequest);
            }
            if (!await db.Courses.AnyAsync(course => course.Id == request.CourseId, ct))
            {
                return new(StatusCodes.Status404NotFound);
            }
            try
            {
                LessonUploadFiles files = new(media, request.CourseId, request.Id, request.Size, format);
                using FileStream lease = files.Lock();
                long offset = files.Length;
                if (!files.MatchesDescriptor(request.Size) || offset > request.Size)
                {
                    return new(StatusCodes.Status409Conflict);
                }
                return request.Operation switch
                {
                    UploadOperation.Read => new(StatusCodes.Status200OK, offset),
                    UploadOperation.Append => await AppendAsync(files, request, offset, ct),
                    UploadOperation.Publish => await PublishAsync(files, request, offset, ct),
                    _ => throw new InvalidOperationException($"Invalid upload operation {request.Operation}"),
                };
            }
            catch (EndOfStreamException exception)
            {
                logger.LogInformation(exception, "Incomplete request body for upload {UploadId}", request.Id);
                return new(StatusCodes.Status400BadRequest);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "Cannot access upload {UploadId}", request.Id);
                return new(StatusCodes.Status503ServiceUnavailable);
            }
        }

        private static async Task<UploadPosition> AppendAsync(LessonUploadFiles files, TransferLessonVideo request, long offset, CancellationToken ct)
        {
            if (request.Offset != offset)
            {
                return new(StatusCodes.Status409Conflict);
            }
            if (request.Body is null || request.Length is not long length || length <= 0
                || length > TransferLessonVideo.ChunkBytes || length > request.Size - offset)
            {
                return new(StatusCodes.Status400BadRequest);
            }
            await files.AppendAsync(request.Body, (int)length, ct);
            return new(StatusCodes.Status200OK, offset + length);
        }

        private async Task<UploadPosition> PublishAsync(LessonUploadFiles files, TransferLessonVideo request, long offset, CancellationToken ct)
        {
            if (offset != request.Size)
            {
                return new(StatusCodes.Status409Conflict);
            }
            if (request.Details is not { } details || string.IsNullOrWhiteSpace(details.Title)
                || details.Title.Contains('\0') || details.Description?.Contains('\0') == true)
            {
                return new(StatusCodes.Status400BadRequest);
            }
            await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
            Guid id = details.LessonId ?? request.Id;
            Lesson? lesson = await db.Lessons.FindAsync([id], ct);
            if (lesson is null)
            {
                if (details.LessonId is not null)
                {
                    return new(StatusCodes.Status404NotFound);
                }
                lesson = new Lesson(id);
                db.Lessons.Add(lesson);
            }
            else if (lesson.CourseId == request.CourseId && lesson.VideoPath == files.RelativePath)
            {
                return new(StatusCodes.Status200OK, offset);
            }
            else if (lesson.QuizVersion is not null || lesson.CourseId != request.CourseId || details.LessonId is null || lesson.VideoPath != details.PreviousPath)
            {
                return new(StatusCodes.Status412PreconditionFailed);
            }
            VideoFileStatus validation = await previews.ValidateMediaAsync(files.CompletedFile, files.Format, ct);
            if (validation != VideoFileStatus.Valid)
            {
                return new(StatusCodes.Status422UnprocessableEntity, Rejection: validation);
            }
            files.Finish();
            lesson.CourseId = request.CourseId;
            lesson.Title = details.Title.Trim();
            lesson.Description = details.Description?.Trim();
            lesson.HasSensitiveContent = details.HasSensitiveContent ?? lesson.HasSensitiveContent;
            lesson.VideoPath = files.RelativePath;
            try
            {
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                if (!files.Format.AudioOnly)
                {
                    await previews.PrepareAsync(files.RelativePath, poster: false, ct);
                }
                return new(StatusCodes.Status200OK, offset);
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.SerializationFailure })
            {
                logger.LogInformation(exception, "Course or lesson changed during upload {UploadId}", request.Id);
                return new(StatusCodes.Status409Conflict);
            }
        }
    }
}
