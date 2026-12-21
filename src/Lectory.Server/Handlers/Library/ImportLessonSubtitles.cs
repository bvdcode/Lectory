// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using System.Data;
using System.Globalization;
using System.Text;

namespace Lectory.Server.Handlers.Library
{
    internal record ImportLessonSubtitles(Guid LessonId, string Language, IFormFile File,
        string? PreviousFingerprint = null, string? ExpectedVideoKey = null) : IRequest<LibraryWriteStatus>;

    internal class ImportLessonSubtitlesHandler(
        LectoryDbContext db, MediaLibrary media, ILogger<ImportLessonSubtitlesHandler> logger)
        : IRequestHandler<ImportLessonSubtitles, LibraryWriteStatus>, IRequestHandler<SaveWhisperSubtitles, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(ImportLessonSubtitles request, CancellationToken ct)
        {
            string filename = request.File.FileName.Trim();
            string name = Path.GetFileNameWithoutExtension(filename);
            if (name.Length is 0 or > LessonSubtitleSegment.MaxNameLength
                || filename.IndexOfAny(['/', '\\', ':']) >= 0 || filename.Any(char.IsControl))
            {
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

            return await SaveAsync(request.LessonId, request.Language, name, cues, request.ExpectedVideoKey,
                request.PreviousFingerprint, null, ct);
        }

        public Task<LibraryWriteStatus> Handle(SaveWhisperSubtitles request, CancellationToken ct) =>
            SaveAsync(request.Candidate.Id, request.Language, WhisperCandidate.TrackName,
                request.Cues, request.Candidate.Revision, request.Candidate.Previous?.Fingerprint, request.Candidate, ct);

        private async Task<LibraryWriteStatus> SaveAsync(Guid lessonId, string inputLanguage, string name, SubtitleCue[] cues,
            string? expectedVideoKey, string? previousFingerprint, WhisperCandidate? generated, CancellationToken ct)
        {
            string tag = inputLanguage.Trim();
            if (tag.Length is 0 or > LessonSubtitleSegment.MaxLanguageLength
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
                logger.LogInformation(exception, "Invalid subtitle language for lesson {LessonId}", lessonId);
                return LibraryWriteStatus.InvalidInput;
            }
            string fingerprint = SubtitleFiles.Fingerprint(cues);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    IsolationLevel isolation = generated is null ? IsolationLevel.ReadCommitted : IsolationLevel.RepeatableRead;
                    await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(isolation, ct);
                    string? videoKey = await SubtitleTrackQuery.CurrentVideoKeyAsync(db, media, lessonId, ct);
                    if (videoKey is null)
                    {
                        return LibraryWriteStatus.Missing;
                    }
                    if (expectedVideoKey is not null && videoKey != expectedVideoKey)
                    {
                        return LibraryWriteStatus.Changed;
                    }

                    WhisperLessonResult? result = null;
                    if (generated is not null)
                    {
                        Guid? previousTrackId = generated.Previous?.Id;
                        result = await db.WhisperLessonResults.SingleOrDefaultAsync(entry => entry.LessonId == lessonId
                            && entry.MediaRevision == videoKey && entry.Status == WhisperLogStatus.Processing
                            && entry.GeneratedTrackId == previousTrackId, ct);
                        if (result is null)
                        {
                            return LibraryWriteStatus.Changed;
                        }
                    }

                    (LibraryWriteStatus status, Guid? trackId) = await StageAsync(videoKey);
                    if (status == LibraryWriteStatus.Saved)
                    {
                        if (result is not null)
                        {
                            result.Status = WhisperLogStatus.Saved;
                            result.GeneratedTrackId = trackId;
                            result.Language = language;
                            result.Segments = cues.Length;
                            result.Detail = null;
                        }
                        await db.SaveChangesAsync(ct);
                        await transaction.CommitAsync(ct);
                        if (result is not null)
                        {
                            db.ChangeTracker.Clear();
                        }
                    }
                    return status;
                }
                catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: LessonSubtitleSegment.TrackPositionIndex })
                {
                    logger.LogInformation(exception, "Subtitle track already imported for lesson {LessonId}", lessonId);
                    db.ChangeTracker.Clear();
                    if (generated is not null)
                    {
                        return LibraryWriteStatus.Changed;
                    }
                    if (previousFingerprint is null)
                    {
                        return LibraryWriteStatus.Saved;
                    }
                }
                catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.ForeignKeyViolation })
                {
                    logger.LogInformation(exception, "Lesson {LessonId} was removed during subtitle import", lessonId);
                    db.ChangeTracker.Clear();
                    return LibraryWriteStatus.Missing;
                }
                catch (Exception exception) when (exception is PostgresException
                    { SqlState: PostgresErrorCodes.DeadlockDetected or PostgresErrorCodes.SerializationFailure }
                    || exception is DbUpdateException
                    { InnerException: PostgresException { SqlState: PostgresErrorCodes.DeadlockDetected or PostgresErrorCodes.SerializationFailure } })
                {
                    logger.LogInformation(exception, "Concurrent subtitle import for lesson {LessonId} will be retried", lessonId);
                    db.ChangeTracker.Clear();
                }
                catch (DbUpdateConcurrencyException exception)
                {
                    logger.LogInformation(exception, "Subtitle track changed for lesson {LessonId}", lessonId);
                    db.ChangeTracker.Clear();
                    return LibraryWriteStatus.Changed;
                }
            }
            return LibraryWriteStatus.Changed;

            async Task<(LibraryWriteStatus Status, Guid? TrackId)> StageAsync(string videoKey)
            {
                IQueryable<LessonSubtitleSegment> tracks = db.ForVideo(lessonId, videoKey);
                if (generated is { Previous: null } && await tracks.AnyAsync(ct))
                {
                    return (LibraryWriteStatus.Changed, null);
                }
                LessonSubtitleSegment[] selected = [];
                if (previousFingerprint is string previous)
                {
                    string sourceLanguage = generated?.Previous?.Language ?? language;
                    selected = await tracks.AsTracking()
                        .Where(segment => segment.Language == sourceLanguage && segment.Fingerprint == previous)
                        .OrderBy(segment => segment.Position).ToArrayAsync(ct);
                    if (selected.Length == 0)
                    {
                        return (LibraryWriteStatus.Missing, null);
                    }
                    LessonSubtitleSegment first = selected[0];
                    if (generated?.Previous is { } expected && (first.Id != expected.Id || first.UpdatedAt != expected.UpdatedAt))
                    {
                        return (LibraryWriteStatus.Changed, null);
                    }
                    if (generated is null)
                    {
                        WhisperLessonResult? owner = await db.WhisperLessonResults.SingleOrDefaultAsync(entry =>
                            entry.LessonId == lessonId && entry.GeneratedTrackId == first.Id, ct);
                        if (owner is not null)
                        {
                            owner.GeneratedTrackId = null;
                            owner.Segments = null;
                        }
                    }
                    if (sourceLanguage == language && previous == fingerprint)
                    {
                        first.Name = name;
                        return (LibraryWriteStatus.Saved, first.Id);
                    }
                }

                bool duplicate = await tracks.AnyAsync(segment => segment.Language == language
                    && segment.Fingerprint == fingerprint && segment.Position == 0, ct);
                if (duplicate && generated is not null)
                {
                    return (LibraryWriteStatus.Changed, null);
                }
                db.LessonSubtitleSegments.RemoveRange(selected);
                if (duplicate)
                {
                    return (LibraryWriteStatus.Saved, null);
                }
                Guid trackId = Guid.CreateVersion7();
                db.LessonSubtitleSegments.AddRange(cues.Select((cue, index) => new LessonSubtitleSegment(index == 0 ? trackId : Guid.CreateVersion7())
                {
                    LessonId = lessonId,
                    VideoKey = videoKey,
                    Fingerprint = fingerprint,
                    Language = language,
                    Name = index == 0 ? name : null,
                    Position = index,
                    StartMs = cue.StartMs,
                    EndMs = cue.EndMs,
                    Text = cue.Text,
                }));
                return (LibraryWriteStatus.Saved, trackId);
            }
        }
    }
}
