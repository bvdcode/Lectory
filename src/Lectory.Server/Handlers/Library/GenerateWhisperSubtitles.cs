// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Net;
using System.Text.Json;
using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record GenerateWhisperSubtitles(Guid? LessonId = null) : IRequest;

    internal class GenerateWhisperSubtitlesHandler(LectoryDbContext db, MediaLibrary media, WhisperSettingsStore settingsStore,
        WhisperClient whisper, WhisperLog history, IMediator mediator, ILogger<GenerateWhisperSubtitlesHandler> logger)
        : IRequestHandler<GenerateWhisperSubtitles>
    {
        public async Task Handle(GenerateWhisperSubtitles request, CancellationToken ct)
        {
            WhisperSettings settings = await settingsStore.ReadAsync(ct);
            if (settings.Endpoint() is not Uri endpoint)
            {
                logger.LogDebug("Skipping automatic subtitles: no Whisper endpoint configured");
                return;
            }

            await history.MarkInterruptedAsync(ct);
            IQueryable<WhisperLessonResult> queue = db.WhisperLessonResults.AsNoTracking()
                .Where(entry => entry.Status == WhisperLogStatus.Queued)
                .Include(entry => entry.Lesson);
            if (request.LessonId is Guid target)
            {
                queue = queue.Where(entry => entry.LessonId == target);
            }
            WhisperLessonResult[] queued = await queue.OrderBy(entry => entry.UpdatedAt)
                .ThenBy(entry => entry.LessonId).Take(settings.BatchSize).ToArrayAsync(ct);
            if (request.LessonId is not null || queued.Length > 0)
            {
                foreach (WhisperLessonResult entry in queued)
                {
                    if (await RetryAsync(entry, endpoint, settings, ct) == WhisperStep.Stop)
                    {
                        break;
                    }
                }
                return;
            }

            logger.LogInformation("Looking for up to {BatchSize} lessons without subtitles", settings.BatchSize);
            DateTime started = DateTime.UtcNow;
            var candidates = db.Lessons.AsNoTracking()
                .Where(lesson => lesson.VideoPath != null && lesson.QuizVersion == null)
                .LeftJoin(db.WhisperLessonResults, lesson => lesson.Id, entry => entry.LessonId,
                    (lesson, entry) => new { Lesson = lesson, Result = entry })
                .Select(item => new
                {
                    item.Lesson.Id,
                    item.Lesson.CourseId,
                    SortAt = item.Result == null ? item.Lesson.CreatedAt : item.Result.UpdatedAt,
                    Path = item.Lesson.VideoPath!,
                    SkippedRevision = item.Result != null && (item.Result.Status == WhisperLogStatus.NoSpeech
                        || item.Result.Status == WhisperLogStatus.NoAudio
                        || item.Result.Status == WhisperLogStatus.Failed
                        || item.Result.Status == WhisperLogStatus.Queued
                        || item.Result.Status == WhisperLogStatus.Interrupted
                        || item.Result.Status == WhisperLogStatus.UncertainSpeech) ? item.Result.MediaRevision : null,
                    SubtitleRevisions = db.LessonSubtitleSegments.Where(segment => segment.LessonId == item.Lesson.Id && segment.Position == 0)
                        .Select(segment => segment.VideoKey).ToArray(),
                });
            const int pageSize = 100;
            DateTime afterTime = DateTime.UnixEpoch;
            Guid afterId = Guid.Empty;
            int processed = 0;
            int unavailable = 0;
            bool stopped = false;
            while (!stopped && processed < settings.BatchSize)
            {
                var page = await candidates.Where(item => item.SortAt <= started && (item.SortAt > afterTime
                        || item.SortAt == afterTime && item.Id.CompareTo(afterId) > 0))
                    .OrderBy(item => item.SortAt).ThenBy(item => item.Id).Take(pageSize).ToArrayAsync(ct);
                foreach (var lesson in page)
                {
                    ct.ThrowIfCancellationRequested();
                    if (media.FindFile(lesson.Path) is not MediaFile file)
                    {
                        unavailable++;
                        continue;
                    }
                    string revision;
                    try
                    {
                        revision = file.ReadVideoRevision(lesson.Path);
                    }
                    catch (IOException exception)
                    {
                        logger.LogDebug(exception, "Media changed while checking subtitles for lesson {LessonId}", lesson.Id);
                        continue;
                    }
                    if (lesson.SkippedRevision == revision || lesson.SubtitleRevisions.Contains(revision, StringComparer.Ordinal))
                    {
                        continue;
                    }
                    WhisperCandidate next = new(lesson.Id, lesson.CourseId, file, revision);
                    WhisperStep step = await ProcessAsync(next, endpoint, settings, ct);
                    if (step == WhisperStep.Skip)
                    {
                        continue;
                    }
                    processed++;
                    stopped = step == WhisperStep.Stop;
                    if (stopped || processed >= settings.BatchSize)
                    {
                        break;
                    }
                }
                if (page.Length < pageSize)
                {
                    break;
                }
                afterTime = page[^1].SortAt;
                afterId = page[^1].Id;
            }
            logger.LogInformation("Processed {Count} lessons for automatic subtitles, {UnavailableCount} media files unavailable", processed, unavailable);
        }

        private async Task<WhisperStep> RetryAsync(WhisperLessonResult entry, Uri endpoint, WhisperSettings settings, CancellationToken ct)
        {
            if (entry.Lesson.VideoPath is not string path || media.FindFile(path) is not MediaFile file)
            {
                await history.WriteAsync(entry.LessonId, entry.MediaRevision, WhisperLogStatus.Skipped, ct);
                return WhisperStep.Skip;
            }

            LessonSubtitleSegment? previous = await history.GeneratedTrackAsync(entry, ct);
            WhisperCandidate next = new(entry.LessonId, entry.Lesson.CourseId, file, entry.MediaRevision, entry.Language, previous);
            return await ProcessAsync(next, endpoint, settings, ct, entry);
        }

        private async Task<WhisperStep> ProcessAsync(WhisperCandidate next,
            Uri endpoint, WhisperSettings settings, CancellationToken ct, WhisperLessonResult? queued = null)
        {
            if (await SubtitleTrackQuery.CurrentVideoKeyAsync(db, media, next.Id, ct) != next.Revision
                || next.Previous is null && await db.ForVideo(next.Id, next.Revision).AnyAsync(ct))
            {
                if (queued is not null)
                {
                    await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.Skipped, ct);
                }
                return WhisperStep.Skip;
            }
            if (await settingsStore.ReadAsync(ct) != settings)
            {
                return WhisperStep.Stop;
            }
            if (!await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.Processing, ct,
                next.Previous?.Language, next.Previous is null ? null : queued?.Segments))
            {
                return WhisperStep.Skip;
            }

            DirectoryInfo directory = Directory.CreateTempSubdirectory("lectory-whisper-");
            using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
            budget.CancelAfter(TimeSpan.FromHours(2));
            bool saved = false;
            try
            {
                logger.LogInformation("Generating subtitles for lesson {LessonId} in course {CourseId}", next.Id, next.CourseId);
                List<SubtitleCue> cues = [];
                string path = Path.Join(directory.FullName, "lesson.mp3");
                if (await WhisperAudioExtractor.ExtractAsync(next.File, path, budget.Token) is not long offset)
                {
                    logger.LogInformation("Skipping lesson {LessonId}: no audio track", next.Id);
                    await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.NoAudio, ct);
                    return WhisperStep.Skip;
                }
                (string? language, bool uncertain) = await whisper.TranscribeAsync(endpoint, settings, path, directory,
                    cues, offset, 0, budget.Token, next.RequestedLanguage);
                if (cues.Count == 0)
                {
                    WhisperLogStatus reason = uncertain ? WhisperLogStatus.UncertainSpeech : WhisperLogStatus.NoSpeech;
                    logger.LogInformation("No subtitles generated for lesson {LessonId}: {Reason}", next.Id, reason);
                    await history.WriteAsync(next.Id, next.Revision, reason, ct);
                    return WhisperStep.Processed;
                }
                if (await settingsStore.ReadAsync(budget.Token) != settings)
                {
                    logger.LogInformation("Discarded subtitles for lesson {LessonId} because Whisper settings changed", next.Id);
                    await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.Skipped, ct);
                    return WhisperStep.Stop;
                }

                LibraryWriteStatus status = await mediator.Send(new SaveWhisperSubtitles(
                    next, language ?? "und", cues.OrderBy(cue => cue.StartMs).ToArray()), budget.Token);
                switch (status)
                {
                    case LibraryWriteStatus.Saved:
                        saved = true;
                        logger.LogInformation("Saved {CueCount} subtitle segments for lesson {LessonId} ({Language})", cues.Count, next.Id, language ?? "und");
                        break;
                    case LibraryWriteStatus.Changed:
                    case LibraryWriteStatus.Missing:
                        await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.Skipped, ct);
                        logger.LogInformation("Discarded generated subtitles for lesson {LessonId}: {Status}", next.Id, status);
                        break;
                    default:
                        await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.Failed, ct, detail: status.ToString());
                        logger.LogWarning("Could not store generated subtitles for lesson {LessonId}: {Status}", next.Id, status);
                        break;
                }
            }
            catch (Exception exception) when (exception is HttpRequestException { StatusCode: null or HttpStatusCode.Unauthorized
                    or HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.TooManyRequests }
                || exception is HttpRequestException http && (int?)http.StatusCode >= 500
                || exception is OperationCanceledException { InnerException: TimeoutException } && !ct.IsCancellationRequested)
            {
                logger.LogWarning(exception, "Whisper is unavailable while processing lesson {LessonId}", next.Id);
                WhisperLogStatus status = queued is null ? WhisperLogStatus.Skipped : WhisperLogStatus.Queued;
                await history.WriteAsync(next.Id, next.Revision, status, ct, next.RequestedLanguage, detail: exception.Message);
                return WhisperStep.Stop;
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or InvalidOperationException
                or HttpRequestException or JsonException or ArgumentException or NotSupportedException or UnauthorizedAccessException or OverflowException
                || (exception is OperationCanceledException && !ct.IsCancellationRequested))
            {
                logger.LogWarning(exception, "Automatic subtitles failed for lesson {LessonId} in course {CourseId}", next.Id, next.CourseId);
                await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.Failed, ct, detail: exception.Message);
            }
            finally
            {
                directory.Delete(recursive: true);
            }
            if (saved)
            {
                await history.NotifyAsync(ct);
            }
            return WhisperStep.Processed;
        }
    }
}
