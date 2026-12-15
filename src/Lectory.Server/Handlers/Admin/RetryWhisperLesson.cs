// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Database;
using Lectory.Server.Handlers.Library;
using Lectory.Server.Jobs;
using Lectory.Server.Models;
using Lectory.Server.Models.Requests;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace Lectory.Server.Handlers.Admin
{
    internal record RetryWhisperLesson(Guid LessonId, RetryWhisperInput Input) : IRequest<LibraryWriteStatus>;

    internal class RetryWhisperLessonHandler(LectoryDbContext db, MediaLibrary media, WhisperSettingsStore settings,
        WhisperLog history, ISchedulerFactory scheduler) : IRequestHandler<RetryWhisperLesson, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(RetryWhisperLesson request, CancellationToken ct)
        {
            string? language = request.Input.Language?.Trim().ToLowerInvariant();
            if (language is not null && !WhisperLanguages.Codes.Contains(language))
            {
                return LibraryWriteStatus.InvalidInput;
            }
            if ((await settings.ReadAsync(ct)).Endpoint() is null)
            {
                return LibraryWriteStatus.Changed;
            }

            WhisperLessonResult? entry = await db.WhisperLessonResults.AsNoTracking()
                .SingleOrDefaultAsync(item => item.LessonId == request.LessonId, ct);
            if (entry is null)
            {
                return LibraryWriteStatus.Missing;
            }
            if (entry.UpdatedAt != request.Input.At.UtcDateTime
                || entry.Status is WhisperLogStatus.Processing or WhisperLogStatus.Queued or WhisperLogStatus.NoAudio
                || await SubtitleTrackQuery.CurrentVideoKeyAsync(db, media, entry.LessonId, ct) != entry.MediaRevision)
            {
                return LibraryWriteStatus.Changed;
            }

            if (!await history.QueueAsync(entry, language, ct))
            {
                return LibraryWriteStatus.Changed;
            }

            IScheduler quartz = await scheduler.GetScheduler(ct);
            JobDataMap data = new() { [WhisperSubtitleJob.LessonId] = entry.LessonId.ToString() };
            await quartz.TriggerJob(new JobKey(nameof(WhisperSubtitleJob)), data, ct);
            return LibraryWriteStatus.Saved;
        }
    }
}
