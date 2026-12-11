// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services;
using Lectory.Server.Services.Transfers;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Transfers
{
    internal record ReadTransferManifest(Guid CourseId) : IRequest<TransferManifest?>;

    internal class ReadTransferManifestHandler(LectoryDbContext db, TransferFiles files, MediaLibrary media)
        : IRequestHandler<ReadTransferManifest, TransferManifest?>
    {
        public async Task<TransferManifest?> Handle(ReadTransferManifest request, CancellationToken ct)
        {
            Course? course = await db.Courses.AsNoTracking().AsSplitQuery().Include(item => item.Author)
                .Include(item => item.Blocks).Include(item => item.Lessons).SingleOrDefaultAsync(item => item.Id == request.CourseId, ct);
            if (course is null)
            {
                return null;
            }

            ILookup<Guid, LessonAttachment> attachments = (await db.LessonAttachments.AsNoTracking()
                .Where(item => item.Lesson.CourseId == course.Id).OrderBy(item => item.Id).ToArrayAsync(ct)).ToLookup(item => item.LessonId);
            ILookup<Guid, LessonSubtitleSegment> subtitles = (await db.LessonSubtitleSegments.AsNoTracking()
                .Where(item => item.Lesson.CourseId == course.Id).OrderBy(item => item.Language)
                .ThenBy(item => item.Fingerprint).ThenBy(item => item.Position).ToArrayAsync(ct)).ToLookup(item => item.LessonId);

            TransferBlock[] blocks = course.Blocks.OrderBy(block => block.Position).ThenBy(block => block.Id)
                .Select(block => new TransferBlock(block.Id, block.Title, block.Position)).ToArray();
            List<TransferLesson> lessons = [];
            foreach (Lesson lesson in course.Lessons.OrderBy(item => item.Title).ThenBy(item => item.Id))
            {
                TransferAssetFile? content = lesson.QuizVersion is Guid quiz
                    ? files.Quiz(course.Id, lesson.Id, quiz)
                    : files.Video(lesson.Id, lesson.VideoPath);
                if (content is null && (lesson.QuizVersion is not null || lesson.VideoPath is not null
                    || string.IsNullOrWhiteSpace(lesson.Description)))
                {
                    throw new InvalidDataException("A lesson file is unavailable.");
                }

                TransferAsset[] assets = attachments[lesson.Id].Select(attachment =>
                    files.Attachment(attachment)?.Asset ?? throw new InvalidDataException("An attachment is unavailable.")).ToArray();
                TransferSubtitle[] tracks = ReadSubtitles(lesson, subtitles[lesson.Id]);
                TransferAsset? lessonCover = lesson.VideoPath is not null ? files.LessonCover(lesson.Id)?.Asset : null;
                lessons.Add(new(lesson.Id, lesson.BlockId, lesson.Title, lesson.Description, content?.Asset, assets, tracks,
                    lesson.HasSensitiveContent, lessonCover));
            }

            TransferAsset? cover = course.CoverVersion is not null
                ? files.Cover(course.Id, course.CoverVersion)?.Asset ?? throw new InvalidDataException("The course cover is unavailable.")
                : null;
            return new TransferManifest(TransferManifest.FormatVersion, course.Title, course.Description, course.Author?.Name,
                cover, blocks, [.. lessons], course.Category, course.Tags, course.HasSensitiveContent);
        }

        private TransferSubtitle[] ReadSubtitles(Lesson lesson, IEnumerable<LessonSubtitleSegment> segments)
        {
            if (lesson.VideoPath is not string path || media.FindFile(path) is not MediaFile video)
            {
                return [];
            }

            string key = video.ReadVideoRevision(path);
            return segments.Where(segment => segment.VideoKey == key)
                .GroupBy(segment => (segment.Language, segment.Fingerprint))
                .Select(track => new TransferSubtitle(track.Key.Language, track.First().Name!,
                    track.Select(segment => new SubtitleCue(segment.StartMs, segment.EndMs, segment.Text)).ToArray()))
                .ToArray();
        }
    }
}
