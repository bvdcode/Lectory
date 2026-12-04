// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Dto;
using Microsoft.EntityFrameworkCore;
using Lectory.Server.Hubs;
using Lectory.Server.Models;
using Lectory.Server.Models.Requests;
using Microsoft.AspNetCore.SignalR;
using Npgsql;

namespace Lectory.Server.Handlers.Study
{
    internal record WriteLessonNote(Guid UserId, Guid LessonId, Guid NoteId, LessonNoteInput? Input, Guid? Revision)
        : IRequest<LibraryWriteStatus>;
    internal class WriteLessonNoteHandler(LectoryDbContext db, IHubContext<StudyHub> hub, ILogger<WriteLessonNoteHandler> logger)
        : IRequestHandler<WriteLessonNote, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(WriteLessonNote request, CancellationToken ct)
        {
            LessonNote? note = await db.LessonNotes.FindAsync([request.NoteId], ct);
            if (note is not null && (note.UserId != request.UserId || note.LessonId != request.LessonId))
            {
                return LibraryWriteStatus.Missing;
            }
            if (request.Input is { } input)
            {
                string text = input.Text.Trim();
                if (text.Length == 0 || text.Contains('\0') || input.AtMs < 0)
                {
                    return LibraryWriteStatus.InvalidInput;
                }
                if (note is null)
                {
                    if (input.Revision is not null || !await db.Lessons.AnyAsync(l => l.Id == request.LessonId, ct))
                    { return LibraryWriteStatus.Missing; }
                    note = new LessonNote(request.NoteId) { UserId = request.UserId, LessonId = request.LessonId };
                    db.LessonNotes.Add(note);
                }
                else if (note.Text == text && note.AtMs == input.AtMs) { return LibraryWriteStatus.Saved; }
                else if (note.Revision != input.Revision) { return LibraryWriteStatus.Changed; }
                note.Text = text;
                note.AtMs = input.AtMs;
                note.Revision = Guid.NewGuid();
            }
            else
            {
                if (note is null)
                {
                    return LibraryWriteStatus.Missing;
                }
                if (note.Revision != request.Revision)
                {
                    return LibraryWriteStatus.Changed;
                }
                db.LessonNotes.Remove(note);
            }
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException ||
                exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation })
            {
                logger.LogInformation(exception, "Note changed during update for lesson {LessonId}", request.LessonId);
                return LibraryWriteStatus.Changed;
            }
            await hub.Clients.User(request.UserId.ToString()).SendAsync("NotesChanged", request.LessonId, ct);
            return LibraryWriteStatus.Saved;
        }
    }
}
