// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadCourses : IRequest<CourseDto[]>;

    internal class ReadCoursesHandler(LectoryDbContext db) : IRequestHandler<ReadCourses, CourseDto[]>
    {
        public Task<CourseDto[]> Handle(ReadCourses request, CancellationToken ct)
        {
            return db.Courses.AsNoTracking().OrderBy(course => course.Title).ThenBy(course => course.Id)
                .Select(course => new CourseDto
                {
                    Id = course.Id,
                    CreatedAt = course.CreatedAt,
                    Title = course.Title,
                    Description = course.Description,
                    AuthorName = course.Author == null ? null : course.Author.Name,
                    CoverVersion = course.CoverVersion,
                    LessonCount = course.Lessons.Count,
                }).ToArrayAsync(ct);
        }
    }
}
