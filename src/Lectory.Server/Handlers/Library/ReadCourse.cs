// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadCourse(Guid Id) : IRequest<CourseShelfDto?>;

    internal class ReadCourseHandler(LectoryDbContext db) : IRequestHandler<ReadCourse, CourseShelfDto?>
    {
        public Task<CourseShelfDto?> Handle(ReadCourse request, CancellationToken ct)
        {
            return db.Courses.AsNoTracking().Where(course => course.Id == request.Id)
                .Select(course => new CourseShelfDto(
                    new CourseDto
                    {
                        Id = course.Id,
                        Title = course.Title,
                        Description = course.Description,
                        AuthorName = course.Author == null ? null : course.Author.Name,
                        CoverVersion = course.CoverVersion,
                        LessonCount = course.Lessons.Count,
                    },
                    course.Lessons.OrderBy(lesson => lesson.Title).ThenBy(lesson => lesson.Id)
                        .Select(lesson => new LessonDto
                        {
                            Id = lesson.Id,
                            CourseId = course.Id,
                            CourseTitle = course.Title,
                            Title = lesson.Title,
                            Description = lesson.Description,
                        }).ToArray())).SingleOrDefaultAsync(ct);
        }
    }
}
