// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record CleanRemovedMedia(Guid? TaskId = null) : IRequest;

    internal class CleanRemovedMediaHandler(LectoryDbContext db, RemovedMediaFiles files, ILogger<CleanRemovedMediaHandler> logger)
        : IRequestHandler<CleanRemovedMedia>
    {
        public async Task Handle(CleanRemovedMedia request, CancellationToken ct)
        {
            IQueryable<MediaRemoval> tasks = db.MediaRemovals;
            if (request.TaskId is Guid id) { tasks = tasks.Where(task => task.Id == id); }
            foreach (MediaRemoval task in await tasks.OrderBy(t => t.CreatedAt).ToArrayAsync(ct))
            {
                try
                {
                    await CleanAsync(task, ct);
                    db.MediaRemovals.Remove(task);
                    await db.SaveChangesAsync(ct);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbUpdateException)
                {
                    db.Entry(task).State = EntityState.Detached;
                    logger.LogWarning(exception, "Media cleanup {TaskId} could not finish", task.Id);
                }
            }
        }

        private async Task CleanAsync(MediaRemoval task, CancellationToken ct)
        {
            string course = $"courses/{task.CourseId:N}";
            HashSet<string> folders = new(StringComparer.Ordinal);
            if (task.WholeCourse)
            {
                files.RemoveCourseArt(course);
                folders.UnionWith(files.UploadFolders(course));
            }
            foreach (string path in task.VideoPaths)
            {
                if (RemovedMediaFiles.ManagedVideo(path, out Guid owner) && (owner == task.CourseId
                    || !await db.Courses.AnyAsync(item => item.Id == owner, ct)))
                {
                    folders.Add(path[..path.LastIndexOf('/')]);
                }
            }
            foreach (string folder in folders)
            {
                using FileStream? upload = files.LockFile(folder + "/upload.lock");
                foreach (string path in files.Videos(folder))
                {
                    if (await db.Lessons.AnyAsync(lesson => lesson.VideoPath == path, ct)) { continue; }
                    using FileStream? lease = files.LockFile(path);
                    if (lease is not null && !await db.Lessons.AnyAsync(lesson => lesson.VideoPath == path, ct))
                    {
                        files.RemoveVideo(path, lease);
                    }
                }
                files.FinishUploadFolder(folder);
                files.PruneCourse(folder[..folder.IndexOf("/lessons/", StringComparison.Ordinal)]);
            }

            foreach (Guid lesson in task.LessonIds)
            {
                if (!await db.Lessons.AnyAsync(item => item.Id == lesson, ct)) { files.RemoveLessonFiles(task.CourseId, lesson); }
            }
            files.PruneCourse(course);
        }
    }
}
