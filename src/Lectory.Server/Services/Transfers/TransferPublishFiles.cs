// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using Lectory.Server.Models.Transfers;

namespace Lectory.Server.Services.Transfers
{
    internal class TransferPublishFiles(MediaLibrary media, TransferJobStore store, CourseCoverStorage covers,
        QuizPackages quizzes, LessonAttachmentStorage attachments, LessonPreviews previews, RemovedMediaFiles removed,
        LessonCoverStorage lessonCovers)
    {
        public async Task<string> SaveCoverAsync(Guid course, TransferAsset asset, CancellationToken ct)
        {
            byte[] content = await File.ReadAllBytesAsync(store.DownloadPath(course, asset), ct);
            return await covers.StoreAsync(course, Convert.ToBase64String(content), ct)
                ?? throw new InvalidDataException("Invalid downloaded cover.");
        }

        public async Task<string> SaveVideoAsync(Guid course, Guid lesson, TransferAsset asset, CancellationToken ct)
        {
            string pending = store.DownloadPath(course, asset);
            string extension = Path.GetExtension(asset.Name);
            if (await previews.ValidateVideoAsync(pending, extension[1..], ct) != VideoFileStatus.Valid)
            {
                throw new InvalidDataException("Invalid downloaded video.");
            }

            DirectoryInfo directory = MediaLibrary.CreateStorageDirectory(CourseDirectory(course), "lessons");
            DirectoryInfo target = MediaLibrary.CreateStorageDirectory(directory, lesson.ToString("N"));
            string name = "video" + extension;
            File.Move(pending, Path.Join(target.FullName, name), overwrite: true);
            return VideoPath(course, lesson, extension);
        }

        public async Task SaveQuizAsync(Guid course, Guid lesson, TransferAsset asset, CancellationToken ct)
        {
            quizzes.Remove(course, lesson, course);
            await using FileStream source = Open(course, asset);
            FormFile file = new(source, 0, source.Length, "file", asset.Name);
            await quizzes.ImportAsync(course, lesson, course, file, [], ct);
        }

        public async Task SaveAttachmentAsync(Guid course, Guid lesson, TransferAsset asset, CancellationToken ct)
        {
            attachments.Delete(lesson, asset.Id);
            await using FileStream source = Open(course, asset);
            FormFile file = new(source, 0, source.Length, "file", asset.Name);
            await attachments.WriteAsync(lesson, asset.Id, file, ct);
        }

        public async Task SaveLessonCoverAsync(Guid course, Guid lesson, TransferAsset asset, CancellationToken ct)
        {
            await using FileStream image = Open(course, asset);
            if (!await lessonCovers.StoreAsync(lesson, image, image.Length, ct))
            {
                throw new InvalidDataException("Invalid downloaded lesson cover.");
            }
        }

        public void RecoverUnpublishedVideo(Guid course, TransferManifest manifest)
        {
            for (int index = 0; index < manifest.Lessons.Length; index++)
            {
                TransferAsset asset = manifest.Lessons[index].Content;
                if (asset.Kind != TransferFileKind.Video)
                {
                    continue;
                }

                string relative = VideoPath(course, TransferIds.Ordered(course, index), Path.GetExtension(asset.Name));
                if (media.ResolveFile(relative) is string path && new FileInfo(path).Length == asset.Size)
                {
                    File.Move(path, store.DownloadPath(course, asset), overwrite: true);
                }
            }
        }

        public void ClearUnpublished(Guid course, TransferManifest manifest)
        {
            DirectoryInfo directory = CourseDirectory(course);
            directory.Delete(recursive: true);
            for (int index = 0; index < manifest.Lessons.Length; index++)
            {
                if (manifest.Lessons[index].Attachments.Length > 0 || manifest.Lessons[index].Cover is not null)
                {
                    removed.RemoveLessonFiles(course, TransferIds.Ordered(course, index));
                }
            }
        }

        private DirectoryInfo CourseDirectory(Guid course)
        {
            DirectoryInfo root = MediaLibrary.CreateStorageDirectory(Directory.CreateDirectory(media.Root), "courses");
            return MediaLibrary.CreateStorageDirectory(root, course.ToString("N"));
        }

        private static string VideoPath(Guid course, Guid lesson, string extension)
            => $"courses/{course:N}/lessons/{lesson:N}/video{extension}";

        private FileStream Open(Guid course, TransferAsset asset) => new(store.DownloadPath(course, asset),
            FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true);
    }
}
