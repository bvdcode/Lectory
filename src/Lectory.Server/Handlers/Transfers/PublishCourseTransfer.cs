// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Handlers.Library;
using Lectory.Server.Models;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services;
using Lectory.Server.Services.Transfers;
using System.Globalization;

namespace Lectory.Server.Handlers.Transfers
{
    internal record PublishCourseTransfer(Guid Id, TransferManifest Manifest) : IRequest<Guid>;

    internal class PublishCourseTransferHandler(LectoryDbContext db, MediaLibrary media, TransferPublishFiles storage,
        ILogger<PublishCourseTransferHandler> logger) : IRequestHandler<PublishCourseTransfer, Guid>
    {
        public async Task<Guid> Handle(PublishCourseTransfer request, CancellationToken ct)
        {
            TransferManifest manifest = request.Manifest;
            Course course = new(request.Id)
            {
                Title = manifest.Title.Trim(),
                Description = manifest.Description,
                HasSensitiveContent = manifest.HasSensitiveContent,
            };

            CourseClassification.Apply(course, manifest.Category, manifest.Tags);
            storage.ClearUnpublished(course.Id, manifest);
            if (manifest.Cover is TransferAsset cover)
            {
                course.CoverVersion = await storage.SaveCoverAsync(course.Id, cover, ct);
            }

            Dictionary<Guid, Guid> blocks = [];
            for (int index = 0; index < manifest.Blocks.Length; index++)
            {
                TransferBlock block = manifest.Blocks[index];
                Guid id = TransferIds.Ordered(course.Id, index, block: true);
                course.Blocks.Add(new CourseBlock(id) { Title = block.Title.Trim(), Position = block.Position });
                blocks.Add(block.Id, id);
            }

            for (int index = 0; index < manifest.Lessons.Length; index++)
            {
                TransferLesson entry = manifest.Lessons[index];
                Lesson lesson = new(TransferIds.Ordered(course.Id, index))
                {
                    Title = entry.Title.Trim(),
                    Description = entry.Description,
                    HasSensitiveContent = entry.HasSensitiveContent,
                    BlockId = entry.BlockId is Guid source ? blocks[source] : null,
                };
                course.Lessons.Add(lesson);
                await SaveContentAsync(course.Id, lesson, entry, ct);
                if (entry.Cover is TransferAsset lessonCover)
                {
                    await storage.SaveLessonCoverAsync(course.Id, lesson.Id, lessonCover, ct);
                }
                foreach (TransferAsset asset in entry.Attachments)
                {
                    await storage.SaveAttachmentAsync(course.Id, lesson.Id, asset, ct);
                    db.LessonAttachments.Add(new LessonAttachment(TransferIds.Attachment(course.Id, asset.Id))
                    { Lesson = lesson, LessonId = lesson.Id, Name = asset.Name, SizeBytes = asset.Size, StorageId = asset.Id });
                }
            }

            await CourseAuthorChanges.ApplyAsync(db, course, manifest.Author, ct);
            db.Courses.Add(course);
            await CourseAuthorChanges.SaveAsync(db, course, logger, ct);
            return course.Id;
        }

        private async Task SaveContentAsync(Guid course, Lesson lesson, TransferLesson entry, CancellationToken ct)
        {
            switch (entry.Content)
            {
                case null:
                    break;
                case { Kind: TransferFileKind.Quiz } quiz:
                    await storage.SaveQuizAsync(course, lesson.Id, quiz, ct);
                    lesson.QuizVersion = course;
                    break;
                case { Kind: TransferFileKind.Video } mediaFile:
                    lesson.VideoPath = await storage.SaveVideoAsync(course, lesson.Id, mediaFile, ct);
                    if (entry.Subtitles.Length > 0)
                    {
                        SaveSubtitles(lesson, entry.Subtitles);
                    }
                    break;
                default:
                    throw new InvalidDataException("Unsupported lesson during import.");
            }
        }

        private void SaveSubtitles(Lesson lesson, TransferSubtitle[] tracks)
        {
            string path = lesson.VideoPath!;
            MediaFile file = media.FindFile(path) ?? throw new InvalidDataException("Imported video file disappeared.");
            string videoKey = file.ReadVideoRevision(path);
            foreach (TransferSubtitle track in tracks)
            {
                string language = CultureInfo.GetCultureInfo(track.Language).Name;
                string fingerprint = SubtitleFiles.Fingerprint(track.Cues);
                db.LessonSubtitleSegments.AddRange(track.Cues.Select((cue, index) =>
                    new LessonSubtitleSegment(Guid.CreateVersion7())
                    {
                        Lesson = lesson,
                        LessonId = lesson.Id,
                        VideoKey = videoKey,
                        Language = language,
                        Fingerprint = fingerprint,
                        Name = index == 0 ? track.Name : null,
                        Position = index,
                        StartMs = cue.StartMs,
                        EndMs = cue.EndMs,
                        Text = cue.Text,
                    }));
            }
        }
    }
}
