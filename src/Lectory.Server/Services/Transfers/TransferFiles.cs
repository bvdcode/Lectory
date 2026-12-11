// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using Lectory.Server.Models.Transfers;

namespace Lectory.Server.Services.Transfers
{
    internal class TransferFiles(MediaLibrary media, CourseCoverStorage covers, QuizPackages quizzes, LessonAttachmentStorage attachments,
        LessonCoverStorage lessonCovers)
    {
        public TransferAssetFile? Cover(Guid courseId, string? version) =>
            Describe(TransferFileKind.Cover, courseId, "cover" + Path.GetExtension(version), covers.Read(courseId, version)?.PhysicalPath);

        public TransferAssetFile? Video(Guid lessonId, string? path) =>
            path is not null
                ? Describe(TransferFileKind.Video, lessonId, "video" + Path.GetExtension(path).ToLowerInvariant(), media.FindFile(path)?.PhysicalPath)
                : null;

        public TransferAssetFile? Quiz(Guid courseId, Guid lessonId, Guid version) =>
            Describe(TransferFileKind.Quiz, lessonId, "quiz.zip", quizzes.PathFor(courseId, lessonId, version));

        public TransferAssetFile? Attachment(LessonAttachment record) =>
            Describe(TransferFileKind.Attachment, record.Id, record.Name, attachments.Resolve(record.LessonId, record.StorageId));

        public TransferAssetFile? LessonCover(Guid lessonId) =>
            Describe(TransferFileKind.LessonCover, lessonId, "lesson-cover", lessonCovers.Resolve(lessonId));

        private static TransferAssetFile? Describe(TransferFileKind kind, Guid id, string name, string? path)
        {
            if (path is null)
            {
                return null;
            }

            FileInfo file = new(path);
            if (!file.Exists || file.Length <= 0)
            {
                return null;
            }

            string revision = WatchedTimeline.VideoKey(FormattableString.Invariant($"{file.FullName}|{file.Length}|{file.LastWriteTimeUtc.Ticks}"));
            return new(new TransferAsset(kind, id, name, file.Length, revision), path);
        }
    }
}
