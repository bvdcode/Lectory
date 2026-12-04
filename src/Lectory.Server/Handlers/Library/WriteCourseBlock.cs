// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Requests;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lectory.Server.Handlers.Library
{
    internal record WriteCourseBlock(Guid Course, Guid? Id, CourseBlockInput? Input) : IRequest<LibraryWriteResult>;
    internal class WriteCourseBlockHandler(LectoryDbContext db, ILogger<WriteCourseBlockHandler> logger) : IRequestHandler<WriteCourseBlock, LibraryWriteResult>
    {
        public async Task<LibraryWriteResult> Handle(WriteCourseBlock request, CancellationToken ct)
        {
            if (!await db.Courses.AnyAsync(c => c.Id == request.Course, ct)) { return new(LibraryWriteStatus.Missing); }
            CourseBlock? block = request.Id is Guid id
                ? await db.CourseBlocks.SingleOrDefaultAsync(b => b.Id == id && b.CourseId == request.Course, ct)
                : new CourseBlock { CourseId = request.Course };
            if (block is null) { return new(LibraryWriteStatus.Missing); }
            if (request.Input is { } input)
            {
                if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Contains('\0')) { return new(LibraryWriteStatus.InvalidInput); }
                if (!request.Id.HasValue) { db.CourseBlocks.Add(block); }
                Guid[] selected = input.LessonIds.Distinct().ToArray();
                Lesson[] members = await db.Lessons.Where(l => l.CourseId == request.Course &&
                    (selected.Contains(l.Id) || l.BlockId == block.Id)).ToArrayAsync(ct);
                if (members.Count(l => selected.Contains(l.Id)) != selected.Length) { return new(LibraryWriteStatus.InvalidInput); }
                foreach (Lesson lesson in members) { lesson.BlockId = selected.Contains(lesson.Id) ? block.Id : null; }
                block.Title = input.Title.Trim();
                block.Position = input.Position;
            }
            else
            {
                foreach (Lesson lesson in await db.Lessons.Where(l => l.BlockId == block.Id).ToArrayAsync(ct)) { lesson.BlockId = null; }
                db.CourseBlocks.Remove(block);
            }
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException e) when (e is DbUpdateConcurrencyException || e.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            { logger.LogInformation(e, "Course contents changed during block update"); return new(LibraryWriteStatus.Changed); }
            return new(LibraryWriteStatus.Saved, block.Id);
        }
    }
}
