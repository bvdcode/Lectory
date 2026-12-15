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
    internal record ImportLessonSubtitles(Guid LessonId, string Language, IFormFile File,
        string? PreviousFingerprint = null, string? ExpectedVideoKey = null, bool OnlyIfEmpty = false,
        LessonSubtitleSegment? GeneratedTrack = null) : IRequest<LibraryWriteStatus>;

    internal class ImportLessonSubtitlesHandler(
        LectoryDbContext db, MediaLibrary media, ILogger<ImportLessonSubtitlesHandler> logger)
        : IRequestHandler<ImportLessonSubtitles, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(ImportLessonSubtitles request, CancellationToken ct)
        {
            string tag = request.Language.Trim();
            string filename = request.File.FileName.Trim();
            string name = Path.GetFileNameWithoutExtension(filename);
            if (name == WhisperCandidate.TrackName && !request.OnlyIfEmpty && request.GeneratedTrack is null)
            {
                name = filename;
            }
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
                language = tag.Equals("und", StringComparison.OrdinalIgnoreCase) ? "und" : CultureInfo.GetCultureInfo(tag).Name;
            }
            catch (CultureNotFoundException exception)
            {
                logger.LogInformation(exception, "Invalid subtitle language for lesson {LessonId}", request.LessonId);
                return LibraryWriteStatus.InvalidInput;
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
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(ct);
                    string? videoKey = await SubtitleTrackQuery.CurrentVideoKeyAsync(db, media, request.LessonId, ct);
                    if (videoKey is null)
                    {
                        return LibraryWriteStatus.Missing;
                    }
                    if (request.ExpectedVideoKey is string expected && videoKey != expected)
                    {
                        return LibraryWriteStatus.Changed;
                    }

                    LibraryWriteStatus status = await StoreAsync(request, language, name, videoKey, fingerprint, cues, ct);
                    if (status == LibraryWriteStatus.Saved)
                    {
                        await db.SaveChangesAsync(ct);
                        await transaction.CommitAsync(ct);
                    }
                    return status;
                }
                catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: LessonSubtitleSegment.TrackPositionIndex })
                {
                    logger.LogInformation(exception, "Subtitle track already imported for lesson {LessonId}", request.LessonId);
                    if (request.GeneratedTrack is not null || request.OnlyIfEmpty)
                    {
                        db.ChangeTracker.Clear();
                        return LibraryWriteStatus.Changed;
                    }
                    if (request.PreviousFingerprint is null)
                    {
                        return LibraryWriteStatus.Saved;
                    }
                    db.ChangeTracker.Clear();
                }
                catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.ForeignKeyViolation })
                {
                    logger.LogInformation(exception, "Lesson {LessonId} was removed during subtitle import", request.LessonId);
                    db.ChangeTracker.Clear();
                    return LibraryWriteStatus.Missing;
                }
                catch (Exception exception) when (exception is PostgresException { SqlState: PostgresErrorCodes.DeadlockDetected }
                    || exception is DbUpdateException
                    { InnerException: PostgresException { SqlState: PostgresErrorCodes.DeadlockDetected } })
                {
                    logger.LogInformation(exception, "Concurrent subtitle import for lesson {LessonId} caused a deadlock", request.LessonId);
                    db.ChangeTracker.Clear();
                }
                catch (DbUpdateConcurrencyException exception)
                {
                    logger.LogInformation(exception, "Subtitle track changed for lesson {LessonId}", request.LessonId);
                    db.ChangeTracker.Clear();
                    return LibraryWriteStatus.Changed;
                }
            }
            return LibraryWriteStatus.Changed;
        }

        private async Task<LibraryWriteStatus> StoreAsync(ImportLessonSubtitles request, string language,
            string name, string videoKey, string fingerprint, SubtitleCue[] cues, CancellationToken ct)
        {
            IQueryable<LessonSubtitleSegment> tracks = db.ForVideo(request.LessonId, videoKey)
                .Where(segment => segment.Language == language);
            if (request.OnlyIfEmpty && await db.ForVideo(request.LessonId, videoKey).AnyAsync(ct))
            {
                return LibraryWriteStatus.Changed;
            }
            if ((request.GeneratedTrack?.Fingerprint ?? request.PreviousFingerprint) is string previous)
            {
                string sourceLanguage = request.GeneratedTrack?.Language ?? language;
                LessonSubtitleSegment[] selected = await db.ForVideo(request.LessonId, videoKey).AsTracking()
                    .Where(segment => segment.Language == sourceLanguage && segment.Fingerprint == previous)
                    .OrderBy(segment => segment.Position).ToArrayAsync(ct);
                if (selected.Length == 0)
                {
                    return LibraryWriteStatus.Missing;
                }
                if (request.GeneratedTrack is { } generated &&
                    (selected[0].Id != generated.Id || selected[0].UpdatedAt != generated.UpdatedAt
                        || selected[0].Name != WhisperCandidate.TrackName))
                {
                    return LibraryWriteStatus.Changed;
                }
                if (sourceLanguage == language && previous == fingerprint)
                {
                    selected[0].Name = name;
                    return LibraryWriteStatus.Saved;
                }
                db.LessonSubtitleSegments.RemoveRange(selected);
            }

            if (await tracks.AnyAsync(segment => segment.Fingerprint == fingerprint && segment.Position == 0, ct))
            {
                if (request.GeneratedTrack is not null)
                {
                    db.ChangeTracker.Clear();
                    return LibraryWriteStatus.Changed;
                }
                return LibraryWriteStatus.Saved;
            }
            db.LessonSubtitleSegments.AddRange(cues.Select((cue, index) => new LessonSubtitleSegment(Guid.CreateVersion7())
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
            }));
            return LibraryWriteStatus.Saved;
        }
    }
}
