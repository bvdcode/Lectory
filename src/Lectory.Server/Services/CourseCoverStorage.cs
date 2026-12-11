// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using Lectory.Server.Models.Requests;

namespace Lectory.Server.Services
{
    internal class CourseCoverStorage(MediaLibrary media, ILogger<CourseCoverStorage> logger)
    {
        public async Task<string?> StoreAsync(Guid courseId, string encoded, CancellationToken ct)
        {
            if (encoded.Length > CourseInput.MaximumEncodedCoverLength)
            {
                return null;
            }

            byte[] bytes = new byte[encoded.Length / 4 * 3];
            if (!Convert.TryFromBase64String(encoded, bytes, out int length)
                || length > CourseInput.MaximumCoverBytes
                || IdentifyImage(bytes.AsSpan(0, length)) is not string extension)
            {
                return null;
            }

            string version = $"{Guid.NewGuid():N}{extension}";
            DirectoryInfo courses = MediaLibrary.CreateStorageDirectory(Directory.CreateDirectory(media.Root), "courses");
            DirectoryInfo course = MediaLibrary.CreateStorageDirectory(courses, $"{courseId:N}");
            DirectoryInfo covers = MediaLibrary.CreateStorageDirectory(course, "covers");
            string file = Path.Combine(covers.FullName, version);

            FileStream stream = new(file, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 4096, useAsync: true);
            try
            {
                await using (stream)
                {
                    await stream.WriteAsync(bytes.AsMemory(0, length), ct);
                    await stream.FlushAsync(ct);
                }
                return version;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or OperationCanceledException)
            {
                logger.LogWarning(exception, "Could not write the cover for course {CourseId}", courseId);
                Delete(courseId, version);
                throw;
            }
        }

        public MediaFile? Read(Guid courseId, string? version)
        {
            if (version is null || version.Length < 36 || !Guid.TryParseExact(version.AsSpan(0, 32), "N", out _))
            {
                return null;
            }

            string? contentType = ContentType(version[32..]);
            return contentType is not null
                && media.ResolveFile($"courses/{courseId:N}/covers/{version}") is string file
                ? new MediaFile(file, contentType)
                : null;
        }

        internal static string? ContentType(string? extension) => extension switch
        {
            ".jpg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".avif" => "image/avif",
            _ => null,
        };

        public void Delete(Guid courseId, string? version)
        {
            try
            {
                if (Read(courseId, version) is MediaFile cover)
                {
                    File.Delete(cover.PhysicalPath);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "Could not remove an unused cover for course {CourseId}", courseId);
            }
        }

        internal static string? IdentifyImage(ReadOnlySpan<byte> data)
        {
            if (data.StartsWith<byte>([0xFF, 0xD8, 0xFF]))
            {
                return ".jpg";
            }
            if (data.StartsWith<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
            {
                return ".png";
            }
            if (data.Length >= 12 && data.StartsWith("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8))
            {
                return ".webp";
            }
            if (data.Length >= 16 && data[4..8].SequenceEqual("ftyp"u8))
            {
                uint size = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(data);
                if (size >= 16 && size <= data.Length && size % 4 == 0)
                {
                    for (int i = 8; i < size; i += 4)
                    {
                        if (i != 12 && (data.Slice(i,4).SequenceEqual("avif"u8) || data.Slice(i,4).SequenceEqual("avis"u8))) { return ".avif"; }
                    }
                }
            }
            return null;
        }
    }
}
