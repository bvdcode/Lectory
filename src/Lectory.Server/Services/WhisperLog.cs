// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Handlers.Library;
using Lectory.Server.Hubs;
using Lectory.Server.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lectory.Server.Services
{
    internal class WhisperLog(LectoryDbContext db, IHubContext<StudyHub> hub, ILogger<WhisperLog> logger)
    {
        private const int HistoryLimit = 100;

        public Task<WhisperLogEntry[]> ReadAsync(CancellationToken ct, int offset = 0) => db.WhisperLessonResults.AsNoTracking()
            .OrderByDescending(entry => entry.UpdatedAt).ThenBy(entry => entry.LessonId).Skip(offset).Take(HistoryLimit)
            .Select(entry => new WhisperLogEntry(entry.LessonId, entry.Lesson.Title, entry.UpdatedAt, entry.Status,
                entry.Language, entry.Status == WhisperLogStatus.Queued ? null : entry.Segments, entry.Detail)).ToArrayAsync(ct);

        public Task<LessonSubtitleSegment?> GeneratedTrackAsync(WhisperLessonResult entry, CancellationToken ct) =>
            entry.GeneratedTrackId is Guid id
                ? db.ForVideo(entry.LessonId, entry.MediaRevision).SingleOrDefaultAsync(track => track.Id == id, ct)
                : Task.FromResult<LessonSubtitleSegment?>(null);

        public async Task<int> BindExistingTracksAsync(CancellationToken ct)
        {
            var matches = await db.WhisperLessonResults.Where(entry => entry.GeneratedTrackId == null && entry.Segments > 0)
                .Select(entry => new
                {
                    Entry = entry,
                    Tracks = db.LessonSubtitleSegments.Where(track => track.LessonId == entry.LessonId
                        && track.VideoKey == entry.MediaRevision && track.Position == 0 && track.Name == WhisperCandidate.TrackName
                        && track.UpdatedAt <= entry.UpdatedAt && (entry.Status == WhisperLogStatus.Queued || track.Language == entry.Language)
                        && db.LessonSubtitleSegments.Count(segment => segment.LessonId == track.LessonId && segment.VideoKey == track.VideoKey
                            && segment.Language == track.Language && segment.Fingerprint == track.Fingerprint) == entry.Segments)
                        .Select(track => track.Id).Take(2).ToArray(),
                })
                .ToArrayAsync(ct);
            int linked = 0;
            foreach (var match in matches.Where(item => item.Tracks.Length == 1))
            {
                match.Entry.GeneratedTrackId = match.Tracks[0];
                linked++;
            }
            await db.SaveChangesAsync(ct);
            return linked;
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
            WhisperLessonResult? entry = await db.WhisperLessonResults.SingleOrDefaultAsync(item => item.LessonId == lesson, ct);
            if (entry is null)
            {
                entry = new WhisperLessonResult { LessonId = lesson };
                db.WhisperLessonResults.Add(entry);
            }
            if (entry.MediaRevision != revision || status == WhisperLogStatus.Processing && segments is null)
            {
                entry.GeneratedTrackId = null;
            }
            if (status is WhisperLogStatus.Processing or WhisperLogStatus.Saved
                || entry.MediaRevision != revision)
            {
                entry.Language = language;
                entry.Segments = segments;
            }
            if (status == WhisperLogStatus.Queued)
            {
                entry.Language = language;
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
            db.Entry(entry).State = EntityState.Detached;
            await NotifyAsync(ct);
            return true;
        }

        public Task NotifyAsync(CancellationToken ct) => hub.Clients.Group(StudyHub.Administrators).SendAsync("WhisperLogChanged", ct);
    }
}
