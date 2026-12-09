// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Lectory.Server.Auth;
using Lectory.Server.Handlers.Library;
using Lectory.Server.Handlers.Study;
using Lectory.Server.Models;
using Lectory.Server.Models.Quiz;
using Lectory.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lectory.Server.Controllers
{
    [ApiController, Authorize, AutoValidateAntiforgeryToken, Route("api/library")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class QuizzesController(IMediator mediator) : ControllerBase
    {
        [HttpPost("categories/{course:guid}/quizzes"), Authorize(Roles = Session.AdminRole)]
        [RequestSizeLimit(QuizPackages.MaxBytes)]
        public async Task<IActionResult> ImportAsync(Guid course, [FromForm] IFormFile file, [FromForm] IFormFile[]? assets,
            [FromQuery] Guid? lesson, [FromQuery] Guid? previous, [FromForm] bool? hasSensitiveContent, CancellationToken ct)
        {
            LibraryWriteResult result = await mediator.Send(new ImportQuiz(course, lesson, previous, file, assets ?? [], hasSensitiveContent), ct);
            return result.Status switch
            {
                LibraryWriteStatus.Saved => Ok(new { result.Id }),
                LibraryWriteStatus.Missing => NotFound(),
                LibraryWriteStatus.StorageUnavailable => StatusCode(StatusCodes.Status503ServiceUnavailable),
                LibraryWriteStatus.Changed => Conflict(),
                _ => BadRequest(),
            };
        }

        [HttpGet("lessons/{id:guid}/quiz/{version:guid}")]
        public async Task<IActionResult> ReadAsync(Guid id, Guid version, CancellationToken ct)
        {
            if (await mediator.Send(new ReadQuizPackage(id,version),ct) is not string path) { return NotFound(); }
            QuizDocument doc = await QuizPackages.ReadAsync(path, ct);
            return Ok(doc.Questions.Select(q => new { q.Text, q.Image, q.Choices, Multiple = q.Correct.Length > 1 }));
        }

        [HttpGet("lessons/{id:guid}/quiz/{version:guid}/document"), Authorize(Roles = Session.AdminRole)]
        public async Task<IActionResult> DocumentAsync(Guid id, Guid version, CancellationToken ct)
            => await mediator.Send(new ReadQuizPackage(id,version),ct) is string path ? Ok(await QuizPackages.ReadAsync(path,ct)) : NotFound();

        [HttpGet("lessons/{id:guid}/quiz/{version:guid}/export"), Authorize(Roles = Session.AdminRole)]
        public async Task<IActionResult> ExportAsync(Guid id, Guid version, CancellationToken ct)
            => await mediator.Send(new ReadQuizPackage(id,version),ct) is string path ? PhysicalFile(path,"application/zip","quiz.zip") : NotFound();

        [HttpGet("lessons/{id:guid}/quiz/{version:guid}/image")]
        public async Task<IActionResult> ImageAsync(Guid id, Guid version, [FromQuery] string name, CancellationToken ct)
        {
            if (await mediator.Send(new ReadQuizPackage(id,version),ct) is not string path ||
                await QuizPackages.ImageAsync(path,name,ct) is not byte[] bytes) { return NotFound(); }
            Response.Headers.XContentTypeOptions="nosniff";
            return File(bytes, CourseCoverStorage.IdentifyImage(bytes) switch
            { ".jpg" => "image/jpeg", ".png" => "image/png", ".webp" => "image/webp", ".avif" => "image/avif",
              _ => throw new InvalidDataException("Unknown image type.") });
        }

        [HttpPost("lessons/{id:guid}/quiz/{version:guid}/grade"), RequestSizeLimit(32768)]
        public async Task<IActionResult> GradeAsync(Guid id, Guid version, [FromBody] int[][] answers, CancellationToken ct)
            => await mediator.Send(new GradeQuiz(Session.GetUserId(User)!.Value,id,version,answers),ct) is { } score ? Ok(score) : BadRequest();
    }
}
