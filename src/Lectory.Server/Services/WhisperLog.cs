// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Handlers.Library;
using Lectory.Server.Hubs;
using Lectory.Server.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using System.Data;

namespace Lectory.Server.Services
{
    internal class WhisperLog(LectoryDbContext db, IHubContext<StudyHub> hub, ILogger<WhisperLog> logger)
    {
        private const int HistoryLimit = 100;

        public Task<WhisperLogEntry[]> ReadAsync(CancellationToken ct, int offset = 0) => db.WhisperLessonResults.AsNoTracking()
            .OrderByDescending(entry => entry.UpdatedAt).ThenBy(entry => entry.LessonId).Skip(offset).Take(HistoryLimit)
            .Select(entry => new WhisperLogEntry(entry.LessonId, entry.Lesson.Title, entry.UpdatedAt, entry.Status,
                entry.Language, entry.Status == WhisperLogStatus.Queued ? null : entry.Segments, entry.Detail)).ToArrayAsync(ct);

        public async Task<bool> QueueAsync(WhisperLessonResult expected, string? language, CancellationToken ct)
        {
            await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
            WhisperLessonResult? entry = await db.WhisperLessonResults.SingleOrDefaultAsync(item => item.Id == expected.Id
                && item.Status == expected.Status && item.UpdatedAt == expected.UpdatedAt, ct);
            if (entry is null)
            {
                return false;
            }
            if (!await db.ForVideo(entry.LessonId, entry.MediaRevision).AnyAsync(ct))
            {
                entry.Segments = null;
            }
            else if (await GeneratedTrackAsync(entry, ct) is null)
            {
                return false;
            }
            entry.Status = WhisperLogStatus.Queued;
            entry.Language = language;
            entry.Detail = null;
            try
            {
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            catch (Exception exception) when (exception is DbUpdateConcurrencyException
                or PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
                or DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } })
            {
                logger.LogInformation(exception, "Whisper retry already changed for lesson {LessonId}", entry.LessonId);
                return false;
            }
            await NotifyAsync(ct);
            return true;
        }

        public async Task<LessonSubtitleSegment?> GeneratedTrackAsync(WhisperLessonResult entry, CancellationToken ct)
        {
            if (entry.Segments is not > 0)
            {
                return null;
            }

            IQueryable<LessonSubtitleSegment> tracks = db.ForVideo(entry.LessonId, entry.MediaRevision);
            LessonSubtitleSegment[] matching = await tracks
                .Where(track => track.Position == 0 && track.Name == WhisperCandidate.TrackName
                    && track.UpdatedAt <= entry.UpdatedAt
                    && tracks.Count(segment => segment.Language == track.Language && segment.Fingerprint == track.Fingerprint) == entry.Segments)
                .Take(2).ToArrayAsync(ct);
            if (matching is not [var selected] || entry.Status != WhisperLogStatus.Queued && selected.Language != entry.Language)
            {
                return null;
            }
            return selected;
        }

        public async Task MarkInterruptedAsync(CancellationToken ct)
        {
            WhisperLessonResult[] interrupted = await db.WhisperLessonResults
                .Where(entry => entry.Status == WhisperLogStatus.Processing).ToArrayAsync(ct);
            if (interrupted.Length > 0)
            {
                foreach (WhisperLessonResult entry in interrupted)
                {
                    entry.Status = WhisperLogStatus.Interrupted;
                }
                await db.SaveChangesAsync(ct);
                await NotifyAsync(ct);
            }
        }

        public async Task<bool> WriteAsync(Guid lesson, string revision, WhisperLogStatus status, CancellationToken ct,
            string? language = null, int? segments = null, string? detail = null)
        {
            if (!await db.Lessons.AnyAsync(entry => entry.Id == lesson, ct))
            {
                return false;
            }
            WhisperLessonResult? entry = await db.WhisperLessonResults.SingleOrDefaultAsync(item => item.LessonId == lesson, ct);
            if (entry is null)
            {
                entry = new WhisperLessonResult { LessonId = lesson };
                db.WhisperLessonResults.Add(entry);
            }
            if (status is WhisperLogStatus.Processing or WhisperLogStatus.Saved or WhisperLogStatus.Skipped
                || entry.MediaRevision != revision)
            {
                entry.Language = language;
                entry.Segments = segments;
            }
            entry.MediaRevision = revision;
            entry.Status = status;
            entry.Detail = detail is { Length: > 500 } ? detail[..500] : detail;
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException || exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.UniqueViolation })
            {
                logger.LogInformation(exception, "Whisper log for lesson {LessonId} was updated concurrently", lesson);
                db.ChangeTracker.Clear();
                return false;
            }
            await NotifyAsync(ct);
            return true;
        }

        private Task NotifyAsync(CancellationToken ct) => hub.Clients.Group(StudyHub.Administrators).SendAsync("WhisperLogChanged", ct);
    }
}
