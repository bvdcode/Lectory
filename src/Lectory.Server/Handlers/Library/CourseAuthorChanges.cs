// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lectory.Server.Handlers.Library
{
    internal static class CourseAuthorChanges
    {
        public static async Task ApplyAsync(LectoryDbContext db, Course course, string? authorName, CancellationToken ct)
        {
            if (authorName is null)
            {
                return;
            }
            string name = authorName.Trim();
            if (name.Length == 0)
            {
                course.Author = null;
                course.AuthorId = null;
                return;
            }
            string normalized = name.ToUpperInvariant();
            CourseAuthor? author = await db.CourseAuthors.SingleOrDefaultAsync(item => item.NormalizedName == normalized, ct);
            if (author is null)
            {
                author = new CourseAuthor { Name = name, NormalizedName = normalized };
                db.CourseAuthors.Add(author);
            }
            course.Author = author;
            course.AuthorId = author.Id;
        }

        public static async Task SaveAsync(LectoryDbContext db, Course course, ILogger logger, CancellationToken ct)
        {
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException exception) when (course.Author is not null && exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: CourseAuthor.NameIndex })
            {
                CourseAuthor pending = course.Author;
                logger.LogDebug("Reusing concurrently created author for course {CourseId}", course.Id);
                db.Entry(pending).State = EntityState.Detached;
                CourseAuthor author = await db.CourseAuthors.SingleAsync(item => item.NormalizedName == pending.NormalizedName, ct);
                course.Author = author;
                course.AuthorId = author.Id;
                await db.SaveChangesAsync(ct);
            }
        }
    }
}
