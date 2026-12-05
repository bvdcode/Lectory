// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Lectory.Server.Auth;
using Lectory.Server.Handlers.Library;
using Lectory.Server.Models;
using Lectory.Server.Models.Dto;
using Lectory.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lectory.Server.Controllers
{
    [ApiController]
    [Authorize]
    [AutoValidateAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Route("api/library/lessons/{lessonId:guid}/subtitles")]
    public class LessonSubtitlesController(IMediator mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<LessonSubtitleTrackDto[]>> ListAsync(Guid lessonId, CancellationToken ct)
            => await mediator.Send(new ReadLessonSubtitleTracks(lessonId), ct) is { } tracks ? Ok(tracks) : NotFound();

        [HttpGet("{language}/{fingerprint}.vtt")]
        public async Task<IActionResult> ReadAsync(Guid lessonId, string language, string fingerprint, CancellationToken ct)
        {
            string? content = await mediator.Send(new ReadLessonSubtitles(lessonId, language, fingerprint), ct);
            return content is null ? NotFound() : Content(content, "text/vtt; charset=utf-8");
        }

        [Authorize(Roles = Session.AdminRole)]
        [HttpPost]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(SubtitleFiles.MaxRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = SubtitleFiles.MaxFileBytes)]
        public async Task<IActionResult> ImportAsync(Guid lessonId, [FromForm] string language, IFormFile file, CancellationToken ct)
        {
            LibraryWriteStatus status = await mediator.Send(new ImportLessonSubtitles(lessonId, language, file), ct);
            return status switch
            {
                LibraryWriteStatus.Saved => NoContent(),
                LibraryWriteStatus.Missing => NotFound(),
                LibraryWriteStatus.InvalidInput => BadRequest(),
                _ => throw new InvalidOperationException($"Unexpected subtitle import status: {status}"),
            };
        }
    }
}
