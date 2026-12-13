// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel;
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
    internal record GenerateWhisperSubtitles : IRequest;

    internal class GenerateWhisperSubtitlesHandler(LectoryDbContext db, MediaLibrary media, WhisperSettingsStore settingsStore,
        WhisperClient whisper, WhisperLog history, IMediator mediator, IMemoryCache cache, ILogger<GenerateWhisperSubtitlesHandler> logger)
        : IRequestHandler<GenerateWhisperSubtitles>
    {
        private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(30);

        public async Task Handle(GenerateWhisperSubtitles request, CancellationToken ct)
        {
            WhisperSettings settings = await settingsStore.ReadAsync(ct);
            if (settings.Endpoint() is not Uri endpoint)
            {
                logger.LogDebug("Skipping automatic subtitles: no Whisper endpoint configured");
                return;
            }

            await history.MarkInterruptedAsync(ct);
            logger.LogInformation("Looking for up to {BatchSize} lessons without subtitles", settings.BatchSize);
            DateTime silenceCutoff = DateTime.UtcNow.AddDays(-1);
            var candidates = db.Lessons.AsNoTracking()
                .Where(lesson => lesson.VideoPath != null && lesson.QuizVersion == null)
                .OrderBy(lesson => lesson.CreatedAt)
                .Select(lesson => new
                {
                    lesson.Id,
                    lesson.CourseId,
                    Path = lesson.VideoPath!,
                    SilentRevision = db.WhisperLessonResults.Where(entry => entry.LessonId == lesson.Id
                        && entry.Status == WhisperLogStatus.NoSpeech && entry.UpdatedAt > silenceCutoff)
                        .Select(entry => entry.MediaRevision).SingleOrDefault(),
                    Revisions = db.LessonSubtitleSegments.Where(segment => segment.LessonId == lesson.Id && segment.Position == 0)
                        .Select(segment => segment.VideoKey).ToArray(),
                });
            List<WhisperCandidate> selected = [];
            await foreach (var lesson in candidates.AsAsyncEnumerable().WithCancellation(ct))
            {
                if (media.FindFile(lesson.Path) is not MediaFile file)
                {
                    if (!cache.TryGetValue((nameof(GenerateWhisperSubtitles), lesson.Id, lesson.Path), out _))
                    {
                        logger.LogWarning("Skipping subtitles for lesson {LessonId} in course {CourseId}: media unavailable at {Path}",
                            lesson.Id, lesson.CourseId, lesson.Path);
                        cache.Set((nameof(GenerateWhisperSubtitles), lesson.Id, lesson.Path), true, RetryDelay);
                    }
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
                if (lesson.SilentRevision != revision && !lesson.Revisions.Contains(revision, StringComparer.Ordinal)
                    && !cache.TryGetValue((nameof(GenerateWhisperSubtitles), lesson.Id, revision, settings), out _))
                {
                    selected.Add(new(lesson.Id, lesson.CourseId, file, revision));
                    if (selected.Count >= settings.BatchSize)
                    {
                        break;
                    }
                }
            }

            logger.LogInformation("Selected {Count} lessons for automatic subtitles", selected.Count);
            foreach (WhisperCandidate next in selected)
            {
                if (await settingsStore.ReadAsync(ct) != settings
                    || !await ProcessAsync(next, endpoint, settings, ct))
                {
                    break;
                }
            }
        }

        private async Task<bool> ProcessAsync(WhisperCandidate next,
            Uri endpoint, WhisperSettings settings, CancellationToken ct)
        {
            if (await SubtitleTrackQuery.CurrentVideoKeyAsync(db, media, next.Id, ct) != next.Revision
                || await db.ForVideo(next.Id, next.Revision).AnyAsync(ct)
                || !await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.Processing, ct))
            {
                return true;
            }

            (string, Guid, string, WhisperSettings) cacheKey = (nameof(GenerateWhisperSubtitles), next.Id, next.Revision, settings);
            DirectoryInfo directory = Directory.CreateTempSubdirectory("lectory-whisper-");
            using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
            budget.CancelAfter(TimeSpan.FromHours(2));
            try
            {
                logger.LogInformation("Generating subtitles for lesson {LessonId} in course {CourseId}", next.Id, next.CourseId);
                List<SubtitleCue> cues = [];
                string path = Path.Join(directory.FullName, "lesson.mp3");
                await WhisperAudioExtractor.ExtractAsync(next.File, path, budget.Token);
                string? language = await whisper.TranscribeAsync(endpoint, settings, path, directory, cues, 0, 0, budget.Token);
                if (cues.Count == 0)
                {
                    logger.LogInformation("Whisper detected no speech in lesson {LessonId}", next.Id);
                    await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.NoSpeech, ct);
                    return true;
                }
                if (await settingsStore.ReadAsync(budget.Token) != settings)
                {
                    logger.LogInformation("Discarded subtitles for lesson {LessonId} because Whisper settings changed", next.Id);
                    await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.Skipped, ct);
                    return false;
                }

                byte[] track = Encoding.UTF8.GetBytes(SubtitleFiles.WriteWebVtt(cues.OrderBy(cue => cue.StartMs)));
                using MemoryStream stream = new(track);
                FormFile file = new(stream, 0, track.Length, "file", "Whisper.vtt");
                LibraryWriteStatus status = await mediator.Send(new ImportLessonSubtitles(
                    next.Id, language ?? "und", file, ExpectedVideoKey: next.Revision, OnlyIfEmpty: true), budget.Token);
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
                        cache.Set(cacheKey, true, RetryDelay);
                        break;
                }
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or InvalidOperationException
                or HttpRequestException or JsonException or Win32Exception or NotSupportedException or UnauthorizedAccessException or OverflowException
                || (exception is OperationCanceledException && !ct.IsCancellationRequested))
            {
                logger.LogWarning(exception, "Automatic subtitles failed for lesson {LessonId} in course {CourseId}", next.Id, next.CourseId);
                cache.Set(cacheKey, true, RetryDelay);
                await history.WriteAsync(next.Id, next.Revision, WhisperLogStatus.Failed, ct, detail: exception.Message);
                if (exception is HttpRequestException http && (http.StatusCode is null or HttpStatusCode.Unauthorized
                    or HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.TooManyRequests || (int?)http.StatusCode >= 500))
                {
                    return false;
                }
            }
            finally
            {
                directory.Delete(recursive: true);
            }
            return true;
        }
    }
}
