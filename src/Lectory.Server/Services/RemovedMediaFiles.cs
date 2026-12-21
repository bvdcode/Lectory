// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;

namespace Lectory.Server.Services
{
    internal class RemovedMediaFiles(MediaLibrary media)
    {
        internal static bool ManagedVideo(string path, out Guid owner)
        {
            owner = Guid.Empty;
            string[] parts = path.Split('/');
            if (parts.Length != 5 || parts[0] != "courses" || !Guid.TryParseExact(parts[1], "N", out owner)
                || parts[2] != "lessons" || !Guid.TryParseExact(parts[3], "N", out _))
            {
                return false;
            }

            string extension = Path.GetExtension(parts[4]);
            return parts[4] == MediaLibrary.VideoFileName(extension) && LessonMediaFormat.FromExtension(extension) is not null;
        }

        internal IEnumerable<string> UploadFolders(string course)
            => GuidDirectories($"{course}/lessons");

        internal IEnumerable<string> Videos(string folder) =>
            Files(folder).Where(name => ManagedVideo(folder + "/" + name, out _)).Select(name => folder + "/" + name);

        internal void RemoveVideo(string relative, FileStream lease)
        {
            string key = new MediaFile(lease.Name, "video").ReadVideoRevision(relative);
            Delete("previews/" + key + ".png");
            Delete("previews/" + key + ".unsupported");
            Delete("previews/" + key + LessonPreviews.PosterSuffix + ".png");
            Delete("previews/" + key + LessonPreviews.PosterSuffix + ".unsupported");
            Delete("previews/" + key + AudioLessonWaveform.Suffix);
            string timeline = "previews/" + key + LessonTimeline.FolderSuffix;
            foreach (string frame in Files(timeline))
            {
                if (Path.GetExtension(frame) is ".png" or ".unsupported")
                {
                    Delete(timeline + "/" + frame);
                }
            }
            Prune(timeline);
            File.Delete(lease.Name);
        }

        internal FileStream? LockFile(string relative)
        {
            string? file = Existing(relative, directory: false);
            return file is null ? null : new FileStream(file, FileMode.Open, FileAccess.Read,
                OperatingSystem.IsWindows() ? FileShare.Delete : FileShare.None);
        }

        internal void FinishUploadFolder(string folder)
        {
            if (Videos(folder).Any()) { return; }
            foreach (string name in Files(folder))
            {
                if (name.EndsWith(".partial", StringComparison.Ordinal) || name == "upload.lock") { Delete(folder + "/" + name); }
            }
            Prune(folder);
        }

        internal void RemoveCourseArt(string course)
        {
            CleanFolder(course + "/covers", [".jpg", ".webp", ".png", ".avif"]);
            foreach (string quiz in GuidDirectories(course + "/quizzes")) { CleanFolder(quiz, [".zip"]); }
        }

        internal void RemoveLessonFiles(Guid courseId, Guid lessonId)
        {
            CleanFolder($"attachments/{lessonId:N}", [".bin"]);
            CleanFolder($"courses/{courseId:N}/quizzes/{lessonId:N}", [".zip"]);
            string cover = LessonCoverStorage.Folder(lessonId);
            Delete(cover + "/cover");
            CleanFolder(cover, [".partial"]);
        }

        internal void PruneCourse(string course)
        {
            Prune(course + "/quizzes");
            Prune(course + "/lessons");
            Prune(course);
        }

        private void CleanFolder(string folder, string[] extensions)
        {
            foreach (string name in Files(folder))
            {
                if (Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out _)
                    && extensions.Contains(Path.GetExtension(name), StringComparer.Ordinal))
                {
                    Delete(folder + "/" + name);
                }
            }
            Prune(folder);
        }

        private IEnumerable<string> GuidDirectories(string relative)
        {
            if (Existing(relative, directory: true) is not string path) { yield break; }
            foreach (DirectoryInfo folder in new DirectoryInfo(path).EnumerateDirectories())
            {
                if ((folder.Attributes & FileAttributes.ReparsePoint) == 0 && Guid.TryParseExact(folder.Name, "N", out _))
                {
                    yield return relative + "/" + folder.Name;
                }
            }
        }

        private IEnumerable<string> Files(string relative)
        {
            if (Existing(relative, directory: true) is not string path) { yield break; }
            foreach (FileInfo file in new DirectoryInfo(path).EnumerateFiles())
            {
                if ((file.Attributes & FileAttributes.ReparsePoint) == 0) { yield return file.Name; }
            }
        }

        private void Prune(string folder)
        {
            if (Existing(folder, directory: true) is string path && !Directory.EnumerateFileSystemEntries(path).Any())
            {
                Directory.Delete(path);
            }
        }

        private void Delete(string relative)
        {
            if (Existing(relative, directory: false) is string path) { File.Delete(path); }
        }

        private string? Existing(string relative, bool directory)
        {
            string full = media.Root;
            string[] parts = relative.Split('/');
            for (int i = 0; i < parts.Length; i++)
            {
                full = Path.Join(full, parts[i]);
                FileAttributes attributes;
                try { attributes = File.GetAttributes(full); }
                catch (FileNotFoundException) { return null; }
                catch (DirectoryNotFoundException) { return null; }
                if ((attributes & FileAttributes.ReparsePoint) != 0
                    || ((attributes & FileAttributes.Directory) != 0) != (i < parts.Length - 1 || directory))
                {
                    return null;
                }
            }
            return full;
        }
    }
}
