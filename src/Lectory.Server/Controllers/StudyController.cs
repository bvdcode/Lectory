// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Lectory.Server.Auth;
using Lectory.Server.Handlers.Study;
using Lectory.Server.Models;
using Lectory.Server.Models.Dto;
using Lectory.Server.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lectory.Server.Controllers
{
    [ApiController, Authorize, AutoValidateAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Route("api/library")]
    public class StudyController(IMediator mediator) : ControllerBase
    {
        private Guid UserId => Session.GetUserId(User)!.Value;

        [HttpGet("progress")]
        public Task<LessonProgressDto[]> ProgressAsync(CancellationToken ct) => mediator.Send(new ReadStudyProgress(UserId), ct);

        [HttpDelete("progress")]
        public async Task<IActionResult> ResetProgressAsync(CancellationToken ct)
            => Result(await mediator.Send(new ResetStudyProgress(UserId), ct));

        [HttpPut("lessons/{id:guid}/read")]
        public async Task<IActionResult> MarkReadAsync(Guid id, CancellationToken ct)
            => Result(await mediator.Send(new CompleteTextLesson(UserId, id), ct));

        [HttpGet("lessons/{id:guid}/playback")]
        public async Task<IActionResult> PlaybackAsync(Guid id, CancellationToken ct)
            => await mediator.Send(new ReadPlayback(UserId, id), ct) is { } state ? Ok(state) : NotFound();

        [HttpPut("lessons/{id:guid}/playback"), RequestSizeLimit(64 * 1024)]
        public async Task<IActionResult> SavePlaybackAsync(Guid id, PlaybackInput input, CancellationToken ct)
            => Result(await mediator.Send(new SavePlayback(UserId, id, input), ct));

        [HttpGet("lessons/{id:guid}/notes")]
        public Task<LessonNoteDto[]> NotesAsync(Guid id, CancellationToken ct) => mediator.Send(new ReadLessonNotes(UserId, id), ct);

        [HttpPut("lessons/{id:guid}/notes/{noteId:guid}")]
        public async Task<IActionResult> SaveNoteAsync(Guid id, Guid noteId, LessonNoteInput input, CancellationToken ct)
            => Result(await mediator.Send(new WriteLessonNote(UserId, id, noteId, input, null), ct));

        [HttpDelete("lessons/{id:guid}/notes/{noteId:guid}")]
        public async Task<IActionResult> DeleteNoteAsync(Guid id, Guid noteId, [FromQuery] Guid revision, CancellationToken ct)
            => Result(await mediator.Send(new WriteLessonNote(UserId, id, noteId, null, revision), ct));

        private IActionResult Result(LibraryWriteStatus status) => status switch
        {
            LibraryWriteStatus.Saved => NoContent(),
            LibraryWriteStatus.Missing => NotFound(),
            LibraryWriteStatus.InvalidInput => BadRequest(),
            LibraryWriteStatus.Changed => Conflict(),
            _ => throw new InvalidOperationException($"Unexpected study write status {status}"),
        };
    }
}
