// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;

namespace Lectory.Server.Services
{
    internal class LessonUploadFiles
    {
        private readonly string _folder;
        private readonly string _partial;
        private readonly string _video;

        public LessonUploadFiles(MediaLibrary media, Guid courseId, Guid id, long size, LessonMediaFormat format)
        {
            DirectoryInfo folder = Directory.CreateDirectory(media.Root);
            foreach (string name in new[] { "courses", courseId.ToString("N"), "lessons", id.ToString("N") })
            {
                folder = MediaLibrary.CreateStorageDirectory(folder, name);
            }
            _folder = folder.FullName;
            Format = format;
            RelativePath = MediaLibrary.VideoPath(courseId, id, format.Extension);
            _video = CheckedPath(MediaLibrary.VideoFileName(format.Extension));
            _partial = CheckedPath(FormattableString.Invariant($"{size}{format.Extension}.partial"));
        }

        public LessonMediaFormat Format { get; }
        public string RelativePath { get; }
        public string CompletedFile => File.Exists(_video) ? _video : _partial;

        public FileStream Lock() => new(CheckedPath("upload.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

        public bool MatchesDescriptor(long size) => (!File.Exists(_video) || new FileInfo(_video).Length == size)
            && Directory.EnumerateFiles(_folder).All(file =>
            Path.GetFileName(file) == "upload.lock" || file == _video || file == _partial);

        public long Length => File.Exists(_video) ? new FileInfo(_video).Length
            : File.Exists(_partial) ? new FileInfo(_partial).Length : 0;

        public async Task AppendAsync(Stream body, int length, CancellationToken ct)
        {
            byte[] bytes = new byte[length];
            await body.ReadExactlyAsync(bytes, ct);
            await using FileStream part = new(_partial, FileMode.Append, FileAccess.Write, FileShare.None, 65536, useAsync: true);
            await part.WriteAsync(bytes, ct);
            await part.FlushAsync(ct);
        }

        public void Finish()
        {
            if (!File.Exists(_video))
            {
                File.Move(_partial, _video);
            }
        }

        private string CheckedPath(string name)
        {
            string path = Path.Combine(_folder, name);
            return new FileInfo(path).LinkTarget is null ? path : throw new IOException("Invalid upload file link.");
        }
    }
}
