// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadCourses(Guid[]? Ids = null) : IRequest<CourseDto[]>;

    internal class ReadCoursesHandler(LectoryDbContext db) : IRequestHandler<ReadCourses, CourseDto[]>
    {
        public Task<CourseDto[]> Handle(ReadCourses request, CancellationToken ct)
        {
            IQueryable<Course> courses = db.Courses.AsNoTracking();
            if (request.Ids is { } ids)
            {
                courses = courses.Where(course => ids.Contains(course.Id));
            }
            return courses.OrderBy(course => course.Title).ThenBy(course => course.Id)
                .Select(course => new CourseDto
                {
                    Id = course.Id,
                    CreatedAt = course.CreatedAt,
                    Title = course.Title,
                    Description = course.Description,
                    AuthorName = course.Author == null ? null : course.Author.Name,
                    Category = course.Category,
                    Tags = course.Tags,
                    CoverVersion = course.CoverVersion,
                    LessonCount = course.Lessons.Count,
                    HasAttachments = db.LessonAttachments.Any(file => file.Lesson.CourseId == course.Id),
                }).ToArrayAsync(ct);
        }
    }
}
