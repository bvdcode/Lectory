// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Study
{
    internal record ReadLessonNotes(Guid UserId, Guid LessonId) : IRequest<LessonNoteDto[]>;
    internal class ReadLessonNotesHandler(LectoryDbContext db) : IRequestHandler<ReadLessonNotes, LessonNoteDto[]>
    {
        public Task<LessonNoteDto[]> Handle(ReadLessonNotes request, CancellationToken ct)
            => db.LessonNotes.Where(n => n.UserId == request.UserId && n.LessonId == request.LessonId)
                .OrderBy(n => n.AtMs).ThenBy(n => n.CreatedAt).Select(n => new LessonNoteDto
                { Id = n.Id, Text = n.Text, AtMs = n.AtMs, Revision = n.Revision }).ToArrayAsync(ct);
    }
}
