// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Net;
using System.Text;
using System.Text.Json;
using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Lectory.Server.Handlers.Library
{
    internal record GenerateWhisperSubtitles(Guid? LessonId = null) : IRequest;

    internal class GenerateWhisperSubtitlesHandler(LectoryDbContext db, MediaLibrary media, WhisperSettingsStore settingsStore,
        WhisperClient whisper, WhisperLog history, IMediator mediator, IMemoryCache cache, ILogger<GenerateWhisperSubtitlesHandler> logger)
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
            if (request.LessonId is Guid target)
            {
                await RetryAsync(target, endpoint, settings, ct);
                return;
            }
            Guid[] queued = await db.WhisperLessonResults.AsNoTracking()
                .Where(entry => entry.Status == WhisperLogStatus.Queued)
                .OrderBy(entry => entry.UpdatedAt).Take(settings.BatchSize)
                .Select(entry => entry.LessonId).ToArrayAsync(ct);
            if (queued.Length > 0)
            {
                foreach (Guid id in queued)
                {
                    if (await RetryAsync(id, endpoint, settings, ct) == WhisperStep.Stop)
                    {
                        break;
                    }
                }
                return;
            }

            logger.LogInformation("Looking for up to {BatchSize} lessons without subtitles", settings.BatchSize);
            var candidates = await db.Lessons.AsNoTracking()
                .Where(lesson => lesson.VideoPath != null && lesson.QuizVersion == null)
                .LeftJoin(db.WhisperLessonResults, lesson => lesson.Id, entry => entry.LessonId,
                    (lesson, entry) => new { Lesson = lesson, Result = entry })
                .OrderBy(item => item.Result == null ? DateTime.UnixEpoch : item.Result.UpdatedAt)
                .ThenBy(item => item.Lesson.CreatedAt)
                .ThenBy(item => item.Lesson.Id)
                .Select(item => new
                {
                    item.Lesson.Id,
                    item.Lesson.CourseId,
                    Path = item.Lesson.VideoPath!,
                    SkippedRevision = item.Result != null && (item.Result.Status == WhisperLogStatus.NoSpeech
                        || item.Result.Status == WhisperLogStatus.NoAudio
                        || item.Result.Status == WhisperLogStatus.Failed
                        || item.Result.Status == WhisperLogStatus.Queued
                        || item.Result.Status == WhisperLogStatus.Interrupted
                        || item.Result.Status == WhisperLogStatus.UncertainSpeech) ? item.Result.MediaRevision : null,
                    Revisions = db.LessonSubtitleSegments.Where(segment => segment.LessonId == item.Lesson.Id && segment.Position == 0)
                        .Select(segment => segment.VideoKey).ToArray(),
                }).ToListAsync(ct);
            int processed = 0;
            foreach (var lesson in candidates)
            {
                ct.ThrowIfCancellationRequested();
                (string, Guid, string) missingKey = (nameof(GenerateWhisperSubtitles), lesson.Id, lesson.Path);
                if (media.FindFile(lesson.Path) is not MediaFile file)
                {
                    if (!cache.TryGetValue(missingKey, out _))
                    {
                        logger.LogWarning("Skipping subtitles for lesson {LessonId} in course {CourseId}: media unavailable at {Path}",
                            lesson.Id, lesson.CourseId, lesson.Path);
                        cache.Set(missingKey, true, new MemoryCacheEntryOptions { SlidingExpiration = TimeSpan.FromDays(1) });
                    }
                    continue;
                }

                cache.Remove(missingKey);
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
                if (lesson.SkippedRevision == revision || lesson.Revisions.Contains(revision, StringComparer.Ordinal))
                {
                    continue;
                }
                if (await settingsStore.ReadAsync(ct) != settings)
                {
                    break;
                }

                WhisperCandidate next = new(lesson.Id, lesson.CourseId, file, revision);
                WhisperStep step = await ProcessAsync(next, endpoint, settings, ct);
                if (step == WhisperStep.Skip)
                {
                    continue;
                }
                processed++;
                if (step == WhisperStep.Stop || processed >= settings.BatchSize)
                {
                    break;
                }
            }
            logger.LogInformation("Processed {Count} lessons for automatic subtitles", processed);
        }

        private async Task<WhisperStep> RetryAsync(Guid id, Uri endpoint, WhisperSettings settings, CancellationToken ct)
        {
            WhisperLessonResult? entry = await db.WhisperLessonResults.AsNoTracking().Include(item => item.Lesson)
                .SingleOrDefaultAsync(item => item.LessonId == id && item.Status == WhisperLogStatus.Queued, ct);
            if (entry is null)
            {
                return WhisperStep.Skip;
            }
            if (entry.Lesson.VideoPath is not string path || media.FindFile(path) is not MediaFile file
                || await SubtitleTrackQuery.CurrentVideoKeyAsync(db, media, id, ct) != entry.MediaRevision)
            {
                await history.WriteAsync(id, entry.MediaRevision, WhisperLogStatus.Skipped, ct);
                return WhisperStep.Skip;
            }

            LessonSubtitleSegment? previous = await history.GeneratedTrackAsync(entry, ct);
            WhisperCandidate next = new(id, entry.Lesson.CourseId, file, entry.MediaRevision, entry.Language, previous);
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
            if (!await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.Processing, ct,
                next.Previous?.Language, next.Previous is null ? null : queued?.Segments))
            {
                return WhisperStep.Skip;
            }

            DirectoryInfo directory = Directory.CreateTempSubdirectory("lectory-whisper-");
            using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
            budget.CancelAfter(TimeSpan.FromHours(2));
            try
            {
                logger.LogInformation("Generating subtitles for lesson {LessonId} in course {CourseId}", next.Id, next.CourseId);
                List<SubtitleCue> cues = [];
                string path = Path.Join(directory.FullName, "lesson.mp3");
                if (!await WhisperAudioExtractor.TryExtractAsync(next.File, path, budget.Token))
                {
                    logger.LogInformation("Skipping lesson {LessonId}: no audio track", next.Id);
                    await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.NoAudio, ct);
                    return WhisperStep.Skip;
                }
                (string? language, bool uncertain) = await whisper.TranscribeAsync(endpoint, settings, path, directory,
                    cues, 0, 0, budget.Token, next.RequestedLanguage);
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

                byte[] track = Encoding.UTF8.GetBytes(SubtitleFiles.WriteWebVtt(cues.OrderBy(cue => cue.StartMs)));
                using MemoryStream stream = new(track);
                FormFile file = new(stream, 0, track.Length, "file", WhisperCandidate.TrackName + ".vtt");
                LibraryWriteStatus status = await mediator.Send(new ImportLessonSubtitles(
                    next.Id, language ?? "und", file, ExpectedVideoKey: next.Revision, OnlyIfEmpty: next.Previous is null,
                    GeneratedTrack: next.Previous), budget.Token);
                switch (status)
                {
                    case LibraryWriteStatus.Saved:
                        await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.Saved, ct, language ?? "und", cues.Count);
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
            catch (Exception exception) when (exception is IOException or InvalidDataException or InvalidOperationException
                or HttpRequestException or JsonException or ArgumentException or NotSupportedException or UnauthorizedAccessException or OverflowException
                || (exception is OperationCanceledException && !ct.IsCancellationRequested))
            {
                logger.LogWarning(exception, "Automatic subtitles failed for lesson {LessonId} in course {CourseId}", next.Id, next.CourseId);
                await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.Failed, ct, detail: exception.Message);
                if (exception is HttpRequestException http && (http.StatusCode is null or HttpStatusCode.Unauthorized
                    or HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.TooManyRequests || (int?)http.StatusCode >= 500))
                {
                    return WhisperStep.Stop;
                }
            }
            finally
            {
                directory.Delete(recursive: true);
            }
            return WhisperStep.Processed;
        }
    }
}
