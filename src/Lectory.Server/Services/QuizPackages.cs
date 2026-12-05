// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.IO.Compression;
using System.Text.Json;
using Lectory.Server.Models.Quiz;

namespace Lectory.Server.Services
{
    internal class QuizPackages(MediaLibrary media, ILogger<QuizPackages> logger)
    {
        internal const int MaxBytes = 32 * 1024 * 1024;
        internal const int MaxPackageBytes = MaxBytes + 256 * 512;
        private const int ImageLimit = 4 * 1024 * 1024;
        private const string Manifest = "quiz.json";
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public async Task<QuizDocument> ImportAsync(Guid course, Guid lesson, Guid version, IFormFile file,
            IFormFile[] assets, CancellationToken ct)
        {
            Dictionary<string, byte[]> images = new(StringComparer.Ordinal);
            byte[] manifest;
            if (Path.GetExtension(file.FileName).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                using Stream input = file.OpenReadStream();
                using ZipArchive zip = new(input, ZipArchiveMode.Read);
                if (zip.Entries.Count > 256 || assets.Length != 0)
                {
                    throw new InvalidDataException("Invalid archive entries.");
                }
                manifest = await ReadEntryAsync(zip.GetEntry(Manifest), 256 * 1024, ct);
                long total = manifest.Length;
                foreach (ZipArchiveEntry entry in zip.Entries.Where(e => e.FullName != Manifest && e.Name.Length > 0))
                {
                    total += entry.Length;
                    if (total > MaxBytes || !ValidPath(entry.FullName) || images.ContainsKey(entry.FullName))
                    {
                        throw new InvalidDataException("Invalid quiz image.");
                    }
                    images.Add(entry.FullName, await ReadEntryAsync(entry, ImageLimit, ct));
                }
                if (zip.Entries.Count(e => e.FullName == Manifest) != 1)
                {
                    throw new InvalidDataException("Expected one quiz manifest.");
                }
            }
            else
            {
                using Stream input = file.OpenReadStream();
                manifest = await ReadBytesAsync(input, file.Length, 256 * 1024, ct);
                foreach (IFormFile asset in assets)
                {
                    string name = "images/" + asset.FileName;
                    if (!ValidPath(name) || images.ContainsKey(name))
                    {
                        throw new InvalidDataException("Invalid image name.");
                    }
                    using Stream image = asset.OpenReadStream();
                    images.Add(name, await ReadBytesAsync(image, asset.Length, ImageLimit, ct));
                }
            }
            QuizDocument document = JsonSerializer.Deserialize<QuizDocument>(manifest, Json) ?? throw new InvalidDataException("Missing quiz.");
            Validate(document, images);
            DirectoryInfo directory = Directory.CreateDirectory(media.Root);
            foreach (string segment in new[] { "courses", course.ToString("N"), "quizzes", lesson.ToString("N") })
            {
                directory = MediaLibrary.CreateStorageDirectory(directory, segment);
            }
            string path = Path.Join(directory.FullName, version.ToString("N") + ".zip");
            await using FileStream destination = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using ZipArchive package = new(destination, ZipArchiveMode.Create, true);
            await WriteAsync(package, Manifest, manifest, ct);
            foreach ((string name, byte[] bytes) in images)
            {
                await WriteAsync(package, name, bytes, ct);
            }
            return document;
        }

        public string? PathFor(Guid course, Guid lesson, Guid version)
            => media.ResolveFile($"courses/{course:N}/quizzes/{lesson:N}/{version:N}.zip");

        public void Remove(Guid course, Guid lesson, Guid version)
        {
            try
            {
                if (PathFor(course, lesson, version) is string path) { File.Delete(path); }
            }
            catch (IOException exception) { logger.LogWarning(exception, "Could not remove quiz package {Version}", version); }
        }

        public static async Task<QuizDocument> ReadAsync(string path, CancellationToken ct)
        {
            await using ZipArchive package = await ZipFile.OpenReadAsync(path,ct);
            byte[] manifest = await ReadEntryAsync(package.GetEntry(Manifest), 256 * 1024, ct);
            return JsonSerializer.Deserialize<QuizDocument>(manifest, Json) ?? throw new InvalidDataException("Missing quiz.");
        }

        public static async Task<byte[]?> ImageAsync(string path, string name, CancellationToken ct)
        {
            if (!ValidPath(name)) { return null; }
            await using ZipArchive package = await ZipFile.OpenReadAsync(path,ct);
            ZipArchiveEntry? entry = package.GetEntry(name);
            return entry is null ? null : await ReadEntryAsync(entry, ImageLimit, ct);
        }

        private static void Validate(QuizDocument doc, Dictionary<string, byte[]> images)
        {
            if (string.IsNullOrWhiteSpace(doc.Title) || doc.Title.Length > 120 || doc.Title.Contains('\0')
                || doc.Questions is not { Length: > 0 and <= 100 })
            {
                throw new InvalidDataException("Invalid quiz title or question count.");
            }
            HashSet<string> used = new(StringComparer.Ordinal);
            foreach (QuizQuestion question in doc.Questions)
            {
                if (question is null || string.IsNullOrWhiteSpace(question.Text) || question.Text.Length > 2000 ||
                    question.Choices is not { Length: >= 2 and <= 20 } || question.Correct is not { Length: > 0 }
                    || question.Correct.Distinct().Count() != question.Correct.Length ||
                    question.Correct.Any(i => i < 0 || i >= question.Choices.Length))
                {
                    throw new InvalidDataException("Invalid quiz question.");
                }
                if (question.Image is not null) { used.Add(question.Image); }
                foreach (QuizChoice choice in question.Choices)
                {
                    if (choice is null || choice.Text?.Length > 1000 || (string.IsNullOrWhiteSpace(choice.Text) && choice.Image is null))
                    {
                        throw new InvalidDataException("An answer requires text or an image.");
                    }
                    if (choice.Image is not null) { used.Add(choice.Image); }
                }
            }
            if (!used.SetEquals(images.Keys) || images.Values.Any(bytes => CourseCoverStorage.IdentifyImage(bytes) is null))
            {
                throw new InvalidDataException("Invalid or missing quiz images.");
            }
        }

        private static bool ValidPath(string name) => name.StartsWith("images/", StringComparison.Ordinal)
            && name.Length <= 180 && name.Split('/').All(p => p.Length > 0 && p is not ("." or "..")
                && p.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.' or ' '));

        private static async Task WriteAsync(ZipArchive package, string name, byte[] data, CancellationToken ct)
        {
            await using Stream output = await package.CreateEntry(name, CompressionLevel.NoCompression).OpenAsync(ct);
            await output.WriteAsync(data, ct);
        }

        private static async Task<byte[]> ReadEntryAsync(ZipArchiveEntry? entry, int limit, CancellationToken ct)
        {
            if (entry is null) { throw new InvalidDataException("Missing quiz entry."); }
            await using Stream input = await entry.OpenAsync(ct);
            return await ReadBytesAsync(input, entry.Length, limit, ct);
        }

        private static async Task<byte[]> ReadBytesAsync(Stream source, long length, int limit, CancellationToken ct)
        {
            if (length <= 0 || length > limit) { throw new InvalidDataException("Quiz entry exceeds the size limit."); }
            byte[] bytes = new byte[(int)length];
            await source.ReadExactlyAsync(bytes, ct);
            if (await source.ReadAsync(new byte[1], ct) != 0) { throw new InvalidDataException("Unexpected entry size."); }
            return bytes;
        }
    }
}
