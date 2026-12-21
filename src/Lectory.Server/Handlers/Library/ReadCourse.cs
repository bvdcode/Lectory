// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadCourse(Guid Id) : IRequest<CourseShelfDto?>;

    internal class ReadCourseHandler(LectoryDbContext db, LessonCoverStorage covers) : IRequestHandler<ReadCourse, CourseShelfDto?>
    {
        public async Task<CourseShelfDto?> Handle(ReadCourse request, CancellationToken ct)
        {
            IQueryable<LessonDto> lessons = db.Lessons.SelectDetails(db, includeVideoPath: false);
            CourseShelfDto? result = await db.Courses.AsNoTracking().AsSplitQuery().Where(course => course.Id == request.Id)
                .Select(course => new CourseShelfDto(
                    new CourseDto
                    {
                        Id = course.Id,
                        CreatedAt = course.CreatedAt,
                        Title = course.Title,
                        Description = course.Description,
                        AuthorName = course.Author == null ? null : course.Author.Name,
                        Category = course.Category,
                        Tags = course.Tags,
                        CoverVersion = course.CoverVersion,
                        HasSensitiveContent = course.HasSensitiveContent,
                        LessonCount = course.Lessons.Count,
                    },
                    lessons.Where(lesson => lesson.CourseId == course.Id)
                        .OrderBy(lesson => lesson.Title).ThenBy(lesson => lesson.Id).ToArray(),
                    course.Blocks.OrderBy(block => block.Position).ThenBy(block => block.Id)
                        .Select(block => new CourseBlockDto { Id = block.Id, Title = block.Title, Position = block.Position })
                        .ToArray()))
                .SingleOrDefaultAsync(ct);
            if (result is not null)
            {
                foreach (LessonDto lesson in result.Lessons.Where(lesson => lesson.QuizVersion is null && !lesson.IsText))
                {
                    lesson.CoverVersion = covers.Revision(lesson.Id);
                }
            }
            return result;
        }
    }
}
