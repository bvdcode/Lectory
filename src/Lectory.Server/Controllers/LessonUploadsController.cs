// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Lectory.Server.Auth;
using Lectory.Server.Handlers.Library;
using Lectory.Server.Models;
using Lectory.Server.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lectory.Server.Controllers
{
    [ApiController]
    [Authorize(Roles = Session.AdminRole)]
    [AutoValidateAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Route("api/library/categories/{courseId:guid}/uploads/{id:guid}/{size:long}/{extension}")]
    public class LessonUploadsController(IMediator mediator) : ControllerBase
    {
        [HttpGet]
        public Task<IActionResult> ReadAsync(Guid courseId, Guid id, long size, string extension, CancellationToken ct)
            => ExecuteAsync(new(courseId, id, size, extension, UploadOperation.Read), ct);

        [HttpPut]
        [Consumes("application/octet-stream")]
        [RequestSizeLimit(TransferLessonVideo.ChunkBytes)]
        public Task<IActionResult> AppendAsync(Guid courseId, Guid id, long size, string extension, [FromQuery] long offset, CancellationToken ct)
            => ExecuteAsync(new(courseId, id, size, extension, UploadOperation.Append, offset, Request.ContentLength, Request.Body), ct);

        [HttpPost]
        public Task<IActionResult> PublishAsync(Guid courseId, Guid id, long size, string extension, UploadLessonDetails details, CancellationToken ct)
            => ExecuteAsync(new(courseId, id, size, extension, UploadOperation.Publish, Details: details), ct);

        private async Task<IActionResult> ExecuteAsync(TransferLessonVideo request, CancellationToken ct)
        {
            UploadPosition result = await mediator.Send(request, ct);
            if (result.Rejection is VideoFileStatus reason)
            {
                return UnprocessableEntity(new { Reason = reason.ToString() });
            }
            return result.Status == StatusCodes.Status200OK ? Ok(new { result.Offset }) : StatusCode(result.Status);
        }
    }
}
