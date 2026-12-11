// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Requests;
using System.Buffers.Binary;

namespace Lectory.Server.Services
{
    internal class LessonCoverStorage(MediaLibrary media)
    {
        private const string PreviewRoot = "previews";

        internal static string Folder(Guid lessonId) => $"{PreviewRoot}/{lessonId:N}";

        public string? Resolve(Guid lessonId) => media.ResolveFile(Folder(lessonId) + "/cover");

        public string? Revision(Guid lessonId) => Resolve(lessonId) is string path
            ? File.GetLastWriteTimeUtc(path).Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : null;

        public void Remove(Guid lessonId)
        {
            if (Resolve(lessonId) is string path)
            {
                File.Delete(path);
            }
        }

        public async Task<bool> StoreAsync(Guid lessonId, Stream image, long length, CancellationToken ct)
        {
            if (length is <= 0 or > CourseInput.MaximumCoverBytes)
            {
                return false;
            }

            byte[] bytes = new byte[(int)length];
            await image.ReadExactlyAsync(bytes, ct);
            if (CourseCoverStorage.IdentifyImage(bytes) is null)
            {
                return false;
            }

            DirectoryInfo root = MediaLibrary.CreateStorageDirectory(Directory.CreateDirectory(media.Root), PreviewRoot);
            DirectoryInfo folder = MediaLibrary.CreateStorageDirectory(root, $"{lessonId:N}");
            string draft = Path.Join(folder.FullName, $"{Guid.NewGuid():N}.partial");
            try
            {
                await using (FileStream stream = new(draft, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    bufferSize: 4096, useAsync: true))
                {
                    await stream.WriteAsync(bytes, ct);
                }
                File.Move(draft, Path.Join(folder.FullName, "cover"), overwrite: true);
            }
            finally
            {
                File.Delete(draft);
            }
            return true;
        }

        public static async Task<string?> ReadContentTypeAsync(FileStream image, CancellationToken ct)
        {
            byte[] header = new byte[Math.Min(image.Length, 16)];
            await image.ReadExactlyAsync(header, ct);
            if (header.Length >= 16 && header.AsSpan(4, 4).SequenceEqual("ftyp"u8))
            {
                uint size = BinaryPrimitives.ReadUInt32BigEndian(header);
                if (size > header.Length && size <= image.Length && size <= CourseInput.MaximumCoverBytes)
                {
                    image.Position = 0;
                    header = new byte[size];
                    await image.ReadExactlyAsync(header, ct);
                }
            }
            image.Position = 0;
            return CourseCoverStorage.ContentType(CourseCoverStorage.IdentifyImage(header));
        }
    }
}
