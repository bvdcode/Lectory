// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record SearchLibrary(Guid UserId, string? Query) : IRequest<LibrarySearchHitDto[]>;

    internal class SearchLibraryHandler(LectoryDbContext db) : IRequestHandler<SearchLibrary, LibrarySearchHitDto[]>
    {
        private const int ResultsPerType = 8;
        private const int ExcerptLength = 150;

        public async Task<LibrarySearchHitDto[]> Handle(SearchLibrary request, CancellationToken ct)
        {
            if (LibrarySearchQuery.Create(request.Query) is not LibrarySearchQuery search)
            {
                return [];
            }

            string pattern = search.Pattern;
            const string escape = LibrarySearchQuery.EscapeCharacter;

            LibrarySearchHitDto[] courses = await search.Courses(db)
                .OrderByDescending(course => EF.Functions.ILike(course.Title, pattern, escape))
                .ThenBy(course => course.Title).ThenBy(course => course.Id)
                .Select(course => new LibrarySearchHitDto(course.Id, null, null, course.Title,
                    course.Author == null ? null : course.Author.Name,
                    course.Description != null && EF.Functions.ILike(course.Description, pattern, escape) ? course.Description : null))
                .Take(ResultsPerType).ToArrayAsync(ct);

            LibrarySearchHitDto[] lessons = await search.Lessons(db)
                .OrderByDescending(lesson => EF.Functions.ILike(lesson.Title, pattern, escape))
                .ThenBy(lesson => lesson.Title).ThenBy(lesson => lesson.Id)
                .Select(lesson => new LibrarySearchHitDto(lesson.CourseId, lesson.Id, null, lesson.Title, lesson.Course.Title,
                    lesson.Description != null && EF.Functions.ILike(lesson.Description, pattern, escape) ? lesson.Description : null))
                .Take(ResultsPerType).ToArrayAsync(ct);

            LibrarySearchHitDto[] notes = await search.Notes(db, request.UserId)
                .OrderByDescending(note => note.UpdatedAt).ThenBy(note => note.Id)
                .Select(note => new LibrarySearchHitDto(note.Lesson.CourseId, note.LessonId, note.Id,
                    note.Lesson.Title, note.Lesson.Course.Title, note.Text))
                .Take(ResultsPerType).ToArrayAsync(ct);

            return [.. courses.Concat(lessons).Concat(notes).Select(hit => hit with { Match = Excerpt(hit.Match, search.Text) })];
        }

        private static string? Excerpt(string? text, string query)
        {
            if (text is null || text.Length <= ExcerptLength)
            {
                return text;
            }

            int match = text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
            int start = Math.Max(0, match - 30);
            int end = Math.Min(text.Length, start + ExcerptLength);
            if (char.IsLowSurrogate(text[start])) { start--; }
            if (end < text.Length && char.IsLowSurrogate(text[end])) { end--; }
            return $"{(start > 0 ? "…" : "")}{text[start..end].Trim()}{(end < text.Length ? "…" : "")}";
        }
    }
}
