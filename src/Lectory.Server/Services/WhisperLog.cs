// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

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

        public Task<WhisperLogEntry[]> ReadAsync(CancellationToken ct) => db.WhisperLessonResults.AsNoTracking()
            .OrderByDescending(entry => entry.UpdatedAt).Take(HistoryLimit)
            .Select(entry => new WhisperLogEntry(entry.LessonId, entry.Lesson.Title, entry.UpdatedAt, entry.Status,
                entry.Language, entry.Segments, entry.Detail)).ToArrayAsync(ct);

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
            entry.MediaRevision = revision;
            entry.Status = status;
            entry.Language = language;
            entry.Segments = segments;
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
