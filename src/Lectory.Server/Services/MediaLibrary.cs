// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;

namespace Lectory.Server.Services
{
    internal class MediaLibrary(IConfiguration configuration, IHostEnvironment environment)
    {
        internal string Root { get; } = Path.GetFullPath(configuration["LECTORY_MEDIA_ROOT"] ?? "data/media",
            environment.ContentRootPath);

        public string[] ListFiles()
        {
            if (!Directory.Exists(Root))
            {
                return [];
            }

            return Directory.EnumerateFiles(Root, "*", new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.ReparsePoint,
            })
                .Where(path => ContentType(path) is not null)
                .Select(path => Path.GetRelativePath(Root, path).Replace(Path.DirectorySeparatorChar, '/'))
                .Where(path => path.Length <= 1024 && !path.Contains('\\'))
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public MediaFile? FindFile(string path)
        {
            string? contentType = ContentType(path);
            return contentType is not null && ResolveFile(path) is string file
                ? new MediaFile(file, contentType)
                : null;
        }

        internal string? ResolveFile(string path)
        {
            if (path.Contains('\\') || path.Contains('\0') || Path.IsPathRooted(path))
            {
                return null;
            }

            string fullPath = Root;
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

            return fullPath;
        }

        internal static DirectoryInfo CreateStorageDirectory(DirectoryInfo parent, string name)
        {
            DirectoryInfo directory = parent.CreateSubdirectory(name);
            if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new IOException("A media storage directory cannot be a symbolic link.");
            }
            return directory;
        }

        private static string? ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".mp4" or ".m4v" => "video/mp4",
            ".m4a" => "audio/mp4",
            ".webm" => "video/webm",
            ".ogv" => "video/ogg",
            _ => null,
        };
    }
}
