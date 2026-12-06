// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Database;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record LibrarySearchQuery(string Text, string Pattern)
    {
        public const int MaxLength = 120;
        public const string EscapeCharacter = "\\";

        public static LibrarySearchQuery? Create(string? input)
        {
            string? text = input?.Trim();
            if (string.IsNullOrEmpty(text) || text.Length > MaxLength)
            {
                return null;
            }

            string escaped = text.Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal);
            return new(text, $"%{escaped}%");
        }

        public IQueryable<Course> Courses(LectoryDbContext db) => db.Courses
            .Where(course => EF.Functions.ILike(course.Title, Pattern, EscapeCharacter)
                || (course.Category != null && EF.Functions.ILike(course.Category, Pattern, EscapeCharacter))
                || (course.Tags != null && course.Tags.Any(tag => EF.Functions.ILike(tag, Pattern, EscapeCharacter)))
                || (course.Author != null && EF.Functions.ILike(course.Author.Name, Pattern, EscapeCharacter))
                || (course.Description != null && EF.Functions.ILike(course.Description, Pattern, EscapeCharacter)));

        public IQueryable<Lesson> Lessons(LectoryDbContext db) => db.Lessons
            .Where(lesson => EF.Functions.ILike(lesson.Title, Pattern, EscapeCharacter)
                || (lesson.Description != null && EF.Functions.ILike(lesson.Description, Pattern, EscapeCharacter)));

        public IQueryable<LessonNote> Notes(LectoryDbContext db, Guid userId) => db.LessonNotes
            .Where(note => note.UserId == userId && EF.Functions.ILike(note.Text, Pattern, EscapeCharacter));
    }
}
