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
using Microsoft.Net.Http.Headers;

namespace Lectory.Server.Controllers
{
    [ApiController]
    [Authorize]
    [AutoValidateAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Route("api/library/lessons/{lessonId:guid}/attachments")]
    public class LessonAttachmentsController(IMediator mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<LessonAttachmentDto[]>> ListAsync(Guid lessonId, CancellationToken ct)
            => await mediator.Send(new ReadLessonAttachments(lessonId), ct) is { } files ? Ok(files) : NotFound();

        [HttpGet("{id:guid}")]
        [HttpHead("{id:guid}")]
        public async Task<IActionResult> DownloadAsync(Guid lessonId, Guid id, CancellationToken ct)
        {
            LessonAttachmentDownload? download = await mediator.Send(new ReadLessonAttachment(lessonId, id), ct);
            if (download is null)
            {
                return NotFound();
            }

            Response.Headers.XContentTypeOptions = "nosniff";
            return File(download.Content, download.ContentType, download.Name, enableRangeProcessing: true);
        }

        [HttpGet("{id:guid}/preview")]
        [HttpHead("{id:guid}/preview")]
        public async Task<IActionResult> PreviewAsync(Guid lessonId, Guid id, CancellationToken ct)
        {
            LessonAttachmentDownload? preview = await mediator.Send(new ReadLessonAttachment(lessonId, id, Preview: true), ct);
            if (preview is null)
            {
                return NotFound();
            }

            ContentDispositionHeaderValue disposition = new("inline");
            disposition.SetHttpFileName(preview.Name);
            Response.GetTypedHeaders().ContentDisposition = disposition;
            Response.Headers.XContentTypeOptions = "nosniff";
            if (AttachmentPreview.RequiresSandbox(preview.ContentType))
            {
                Response.Headers.ContentSecurityPolicy = AttachmentPreview.DocumentPolicy;
                Response.Headers["Referrer-Policy"] = "no-referrer";
            }
            return File(preview.Content, preview.ContentType, enableRangeProcessing: true);
        }

        [Authorize(Roles = Session.AdminRole)]
        [HttpPut("{id:guid}")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(LessonAttachmentStorage.MaxRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = LessonAttachmentStorage.MaxFileBytes)]
        public async Task<IActionResult> AddAsync(Guid lessonId, Guid id, IFormFile file, CancellationToken ct)
            => Result(await mediator.Send(new AddLessonAttachment(lessonId, id, file), ct));

        [Authorize(Roles = Session.AdminRole)]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteAsync(Guid lessonId, Guid id, CancellationToken ct)
            => Result(await mediator.Send(new DeleteLessonAttachment(lessonId, id), ct));

        private IActionResult Result(LibraryWriteStatus status) => status switch
        {
            LibraryWriteStatus.Saved => NoContent(),
            LibraryWriteStatus.Missing => NotFound(),
            LibraryWriteStatus.InvalidInput => BadRequest(),
            LibraryWriteStatus.Changed => Conflict(),
            LibraryWriteStatus.StorageUnavailable => StatusCode(StatusCodes.Status503ServiceUnavailable),
            _ => throw new InvalidOperationException($"Unexpected attachment write status: {status}"),
        };
    }
}
