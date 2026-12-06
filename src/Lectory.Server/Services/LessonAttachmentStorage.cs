// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Services
{
    internal class LessonAttachmentStorage(MediaLibrary media, ILogger<LessonAttachmentStorage> logger)
    {
        private const string Folder = "attachments";
        internal const int MaxFileBytes = 1024 * 1024 * 1024;
        internal const int MaxRequestBytes = MaxFileBytes + 64 * 1024;

        public async Task WriteAsync(Guid lesson, Guid storageId, IFormFile file, CancellationToken ct)
        {
            DirectoryInfo root = Directory.CreateDirectory(media.Root);
            DirectoryInfo parent = MediaLibrary.CreateStorageDirectory(root, Folder);
            DirectoryInfo directory = MediaLibrary.CreateStorageDirectory(parent, lesson.ToString("N"));
            string path = Path.Join(directory.FullName, FileName(storageId));
            bool complete = false;
            try
            {
                await using (FileStream output = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    bufferSize: 81920, useAsync: true))
                {
                    await file.CopyToAsync(output, ct);
                }
                complete = true;
            }
            finally
            {
                if (!complete)
                {
                    Delete(lesson, storageId);
                }
            }
        }

        public FileStream? Open(Guid lesson, Guid storageId)
        {
            if (Resolve(lesson, storageId) is not string path)
            {
                return null;
            }
            try
            {
                return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
                    bufferSize: 81920, useAsync: true);
            }
            catch (IOException exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
            {
                logger.LogDebug(exception, "Attachment {StorageId} was removed during download", storageId);
                return null;
            }
        }

        public void Delete(Guid lesson, Guid storageId)
        {
            try
            {
                if (Resolve(lesson, storageId) is string path)
                {
                    File.Delete(path);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "Could not remove attachment {StorageId}", storageId);
            }
        }

        internal string? Resolve(Guid lesson, Guid storageId) => media.ResolveFile($"{Folder}/{lesson:N}/{FileName(storageId)}");

        private static string FileName(Guid storageId) => $"{storageId:N}.bin";
    }
}
