// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLessonPreview(Guid Id, bool Poster) : IRequest<LessonPreviewFile?>;
    internal class ReadLessonPreviewHandler(LectoryDbContext db, LessonPreviews previews, LessonCoverStorage covers, AudioLessonWaveform waveform,
        ILogger<ReadLessonPreviewHandler> logger) : IRequestHandler<ReadLessonPreview, LessonPreviewFile?>
    {
        public async Task<LessonPreviewFile?> Handle(ReadLessonPreview request, CancellationToken ct)
        {
            string? video = await db.Lessons.Where(l => l.Id == request.Id && l.QuizVersion == null)
                .Select(l => l.VideoPath).SingleOrDefaultAsync(ct);
            if (video is null)
            {
                return null;
            }

            string? cover = covers.Resolve(request.Id);
            if (cover is not null && await OpenAsync(cover, custom: true, ct) is { } custom)
            {
                return custom;
            }
            string? generated = video.EndsWith(LessonMediaFormat.AudioExtension, StringComparison.OrdinalIgnoreCase)
                ? await waveform.PrepareAsync(video, ct)
                : await previews.PrepareAsync(video, request.Poster, ct);
            return generated is null ? null : await OpenAsync(generated, custom: false, ct);
        }

        private async Task<LessonPreviewFile?> OpenAsync(string path, bool custom, CancellationToken ct)
        {
            FileStream? stream = null;
            try
            {
                stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
                    bufferSize: 4096, useAsync: true);
                string? type = custom ? await LessonCoverStorage.ReadContentTypeAsync(stream, ct)
                    : path.EndsWith(AudioLessonWaveform.Suffix, StringComparison.Ordinal) ? "image/svg+xml" : "image/png";
                if (type is null)
                {
                    return null;
                }
                LessonPreviewFile file = new(stream, type);
                stream = null;
                return file;
            }
            catch (FileNotFoundException exception)
            {
                logger.LogDebug(exception, "Lesson preview was removed during a read");
                return null;
            }
            catch (DirectoryNotFoundException exception)
            {
                logger.LogDebug(exception, "Lesson preview folder was removed during a read");
                return null;
            }
            finally
            {
                if (stream is not null)
                {
                    await stream.DisposeAsync();
                }
            }
        }
    }
}
