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
                    course.Lessons.OrderBy(lesson => lesson.Title).ThenBy(lesson => lesson.Id)
                        .Select(lesson => new LessonDto
                        {
                            Id = lesson.Id,
                            CourseId = course.Id,
                            CourseTitle = course.Title,
                            CourseHasSensitiveContent = course.HasSensitiveContent,
                            HasSensitiveContent = lesson.HasSensitiveContent,
                            Title = lesson.Title,
                            QuizVersion = lesson.QuizVersion,
                            IsText = lesson.QuizVersion == null && lesson.VideoPath == null,
                            IsAudio = lesson.VideoPath != null && lesson.VideoPath.ToLower().EndsWith(".m4a"),
                            BlockId = lesson.BlockId,
                            UpdatedAtVersion = lesson.UpdatedAt,
                            Description = lesson.Description,
                            AttachmentCount = db.LessonAttachments.Count(file => file.LessonId == lesson.Id),
                        }).ToArray(),
                    course.Blocks.OrderBy(b => b.Position).ThenBy(b => b.Id).Select(b => new CourseBlockDto { Id=b.Id, Title=b.Title, Position=b.Position }).ToArray())).SingleOrDefaultAsync(ct);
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
