// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using System.Globalization;
using System.Text;

namespace Lectory.Server.Handlers.Library
{
    internal record ImportLessonSubtitles(Guid LessonId, string Language, IFormFile File) : IRequest<LibraryWriteStatus>;

    internal class ImportLessonSubtitlesHandler(
        LectoryDbContext db, MediaLibrary media, ILogger<ImportLessonSubtitlesHandler> logger)
        : IRequestHandler<ImportLessonSubtitles, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(ImportLessonSubtitles request, CancellationToken ct)
        {
            string tag = request.Language.Trim();
            string filename = request.File.FileName.Trim();
            string name = Path.GetFileNameWithoutExtension(filename);
            if (tag.Length is 0 or > LessonSubtitleSegment.MaxLanguageLength
                || name.Length is 0 or > LessonSubtitleSegment.MaxNameLength
                || filename.IndexOfAny(['/', '\\', ':']) >= 0 || filename.Any(char.IsControl)
                || tag.Any(letter => !char.IsAsciiLetterOrDigit(letter) && letter != '-'))
            {
                return LibraryWriteStatus.InvalidInput;
            }

            string language;
            try
            {
                language = CultureInfo.GetCultureInfo(tag).Name;
            }
            catch (CultureNotFoundException exception)
            {
                logger.LogInformation(exception, "Invalid subtitle language for lesson {LessonId}", request.LessonId);
                return LibraryWriteStatus.InvalidInput;
            }

            string? videoKey = await SubtitleTrackQuery.CurrentVideoKeyAsync(db, media, request.LessonId, ct);
            if (videoKey is null)
            {
                return LibraryWriteStatus.Missing;
            }

            SubtitleCue[]? cues;
            try
            {
                cues = await SubtitleFiles.ReadAsync(request.File, Path.GetExtension(filename).ToLowerInvariant(), ct);
            }
            catch (DecoderFallbackException exception)
            {
                logger.LogInformation(exception, "Invalid subtitle encoding for lesson {LessonId}", request.LessonId);
                return LibraryWriteStatus.InvalidInput;
            }

            if (cues is null)
            {
                return LibraryWriteStatus.InvalidInput;
            }

            string fingerprint = SubtitleFiles.Fingerprint(cues);
            if (await db.ForVideo(request.LessonId, videoKey).AnyAsync(segment => segment.Language == language
                && segment.Fingerprint == fingerprint && segment.Position == 0, ct))
            {
                return LibraryWriteStatus.Saved;
            }

            LessonSubtitleSegment[] segments = cues.Select((cue, index) => new LessonSubtitleSegment(Guid.CreateVersion7())
            {
                LessonId = request.LessonId,
                VideoKey = videoKey,
                Fingerprint = fingerprint,
                Language = language,
                Name = index == 0 ? name : null,
                Position = index,
                StartMs = cue.StartMs,
                EndMs = cue.EndMs,
                Text = cue.Text,
            }).ToArray();

            try
            {
                await using IDbContextTransaction transaction =
                    await db.Database.BeginTransactionAsync(ct);
                db.LessonSubtitleSegments.Add(segments[0]);
                await db.SaveChangesAsync(ct);

                db.LessonSubtitleSegments.AddRange(segments.Skip(1));
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                return LibraryWriteStatus.Saved;
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: LessonSubtitleSegment.TrackPositionIndex })
            {
                logger.LogInformation(exception, "Subtitle track already imported for lesson {LessonId}", request.LessonId);
                return LibraryWriteStatus.Saved;
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            {
                logger.LogInformation(exception, "Lesson {LessonId} was removed during subtitle import", request.LessonId);
                return LibraryWriteStatus.Missing;
            }
        }
    }
}
