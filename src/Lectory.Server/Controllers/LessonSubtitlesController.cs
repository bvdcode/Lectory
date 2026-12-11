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
using System.ComponentModel.DataAnnotations;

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
            => Result(await mediator.Send(new ImportLessonSubtitles(lessonId, language, file), ct));

        [Authorize(Roles = Session.AdminRole)]
        [HttpPut("{language}/{fingerprint}")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(SubtitleFiles.MaxRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = SubtitleFiles.MaxFileBytes)]
        public async Task<IActionResult> ReplaceAsync(Guid lessonId, string language, string fingerprint,
            [FromQuery, Required, StringLength(64, MinimumLength = 64)] string videoKey, IFormFile file, CancellationToken ct)
            => Result(await mediator.Send(new ImportLessonSubtitles(lessonId, language, file, fingerprint, videoKey), ct));

        [Authorize(Roles = Session.AdminRole)]
        [HttpDelete("{language}/{fingerprint}")]
        public async Task<IActionResult> DeleteAsync(Guid lessonId, string language, string fingerprint,
            [FromQuery, Required, StringLength(64, MinimumLength = 64)] string videoKey, CancellationToken ct)
            => Result(await mediator.Send(new DeleteLessonSubtitleTrack(lessonId, language, fingerprint, videoKey), ct));

        private IActionResult Result(LibraryWriteStatus status) => status switch
        {
            LibraryWriteStatus.Saved => NoContent(),
            LibraryWriteStatus.Missing => NotFound(),
            LibraryWriteStatus.InvalidInput => BadRequest(),
            LibraryWriteStatus.Changed => Conflict(),
            _ => throw new InvalidOperationException($"Unexpected subtitle write status: {status}"),
        };
    }
}
