// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Quartz.Extensions;
using Lectory.Server.Auth;
using Lectory.Server.Handlers.Admin;
using Lectory.Server.Jobs;
using Lectory.Server.Models;
using Lectory.Server.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quartz;
using System.ComponentModel.DataAnnotations;

namespace Lectory.Server.Controllers
{
    [ApiController, Route("api/admin/whisper"), Authorize(Roles = Session.AdminRole), AutoValidateAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AdminWhisperController(IMediator mediator, ISchedulerFactory scheduler) : ControllerBase
    {
        [HttpGet]
        public Task<WhisperSettings> GetAsync(CancellationToken ct) => mediator.Send(new ReadWhisperSettings(), ct);

        [HttpGet("log")]
        public Task<WhisperLogEntry[]> LogAsync(CancellationToken ct, [FromQuery, Range(0, int.MaxValue)] int offset = 0)
            => mediator.Send(new ReadWhisperLog(offset), ct);

        [HttpGet("languages")]
        public IReadOnlyList<string> Languages() => WhisperLanguages.Codes;

        [HttpPost("log/{lessonId:guid}/retry"), RequestSizeLimit(1024)]
        public async Task<IActionResult> RetryAsync(Guid lessonId, RetryWhisperInput input, CancellationToken ct)
            => await mediator.Send(new RetryWhisperLesson(lessonId, input), ct) switch
            {
                LibraryWriteStatus.Saved => Accepted(),
                LibraryWriteStatus.InvalidInput => BadRequest(),
                LibraryWriteStatus.Missing => NotFound(),
                LibraryWriteStatus.Changed => Conflict(),
                _ => throw new InvalidOperationException("Unexpected transcription status."),
            };

        [HttpPost("run")]
        public async Task<IActionResult> RunAsync()
        {
            await scheduler.TriggerJobAsync<WhisperSubtitleJob>();
            return Accepted();
        }

        [HttpPut, RequestSizeLimit(64 * 1024)]
        public async Task<IActionResult> PutAsync(WhisperSettings input, CancellationToken ct)
            => await mediator.Send(new SaveWhisperSettings(input), ct) ? NoContent() : BadRequest();

        [HttpPost("models"), RequestSizeLimit(16 * 1024)]
        public async Task<IActionResult> ModelsAsync(WhisperModelsInput input, CancellationToken ct)
        {
            (bool validUrl, string[]? models) = await mediator.Send(new ReadWhisperModels(input.Url), ct);
            if (!validUrl)
            {
                return BadRequest();
            }
            return models is null ? StatusCode(StatusCodes.Status502BadGateway) : Ok(models);
        }
    }
}
