// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;

namespace Lectory.Server.Services
{
    internal class MediaLibrary(IConfiguration configuration, IHostEnvironment environment)
    {
        private readonly string _root = Path.GetFullPath(configuration["LECTORY_MEDIA_ROOT"] ?? "data/media",
            environment.ContentRootPath);

        public string[] ListFiles()
        {
            if (!Directory.Exists(_root))
            {
                return [];
            }

            return Directory.EnumerateFiles(_root, "*", new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.ReparsePoint,
            })
                .Where(path => ContentType(path) is not null)
                .Select(path => Path.GetRelativePath(_root, path).Replace(Path.DirectorySeparatorChar, '/'))
                .Where(path => path.Length <= 1024 && !path.Contains('\\'))
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public VideoFile? FindFile(string path)
        {
            string? contentType = ContentType(path);
            if (contentType is null || path.Contains('\\') || path.Contains('\0') || Path.IsPathRooted(path))
            {
                return null;
            }

            string fullPath = _root;
            string[] segments = path.Split('/');
            for (int index = 0; index < segments.Length; index++)
            {
                string segment = segments[index];
                if (segment is "" or "." or ".." || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                {
                    return null;
                }

                fullPath = Path.Join(fullPath, segment);
                FileSystemInfo entry = index + 1 == segments.Length ? new FileInfo(fullPath) : new DirectoryInfo(fullPath);
                if (!entry.Exists || (entry.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    return null;
                }
            }

            return new VideoFile(fullPath, contentType);
        }

        private static string? ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".mp4" or ".m4v" => "video/mp4",
            ".webm" => "video/webm",
            ".ogv" => "video/ogg",
            _ => null,
        };
    }
}
