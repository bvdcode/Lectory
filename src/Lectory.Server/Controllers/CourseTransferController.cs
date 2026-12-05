// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Lectory.Server.Auth;
using Lectory.Server.Handlers.Transfers;
using Lectory.Server.Models;
using Lectory.Server.Models.Transfers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Net;
using System.Text.Json;

namespace Lectory.Server.Controllers
{
    [ApiController]
    [Authorize(Roles = Session.AdminRole)]
    [AutoValidateAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Route("api/library/transfers")]
    public class CourseTransferController(IMediator mediator, ILogger<CourseTransferController> logger) : ControllerBase
    {
        [HttpPost("courses/{courseId:guid}/link")]
        public async Task<IActionResult> ShareAsync(Guid courseId, CancellationToken ct)
        {
            Uri origin = new UriBuilder(Request.Scheme, Request.Host.Host, Request.Host.Port ?? -1).Uri;
            Uri? link = await mediator.Send(new CreateCourseTransferLink(courseId, origin), ct);
            return link is null ? NotFound() : Ok(new { Url = link.AbsoluteUri });
        }

        [HttpPost("preview")]
        [RequestSizeLimit(8192)]
        public async Task<IActionResult> PreviewAsync([FromBody] string link, CancellationToken ct)
        {
            try
            {
                TransferPreview? preview = await mediator.Send(new PreviewCourseTransfer(link), ct);
                return preview is null ? BadRequest() : Ok(preview);
            }
            catch (Exception exception) when (RemoteFailure(exception, ct))
            {
                logger.LogInformation(exception, "Course import preview unavailable");
                return SourceError(exception);
            }
        }

        [HttpPost("imports")]
        [RequestSizeLimit(8192)]
        public async Task<IActionResult> StartAsync([FromBody] string ticket, CancellationToken ct)
        {
            try
            {
                Guid? id = await mediator.Send(new QueueCourseTransfer(ticket), ct);
                return id is null ? Conflict() : Accepted(new { Id = id });
            }
            catch (Exception exception) when (RemoteFailure(exception, ct))
            {
                logger.LogInformation(exception, "Course import could not be queued");
                return SourceError(exception);
            }
        }

        [HttpGet("imports")]
        public async Task<ImportCard[]> ImportsAsync(CancellationToken ct) => await mediator.Send(new ReadImportCards(), ct);

        [HttpGet("imports/{id:guid}")]
        public async Task<IActionResult> StatusAsync(Guid id, CancellationToken ct)
            => await mediator.Send(new ReadCourseTransferProgress(id), ct) is { } status ? Ok(status) : NotFound();

        [HttpPost("imports/{id:guid}/retry")]
        public async Task<IActionResult> RetryAsync(Guid id, CancellationToken ct)
            => ActionResult(await mediator.Send(new RetryCourseImport(id), ct));

        [HttpDelete("imports/{id:guid}")]
        public async Task<IActionResult> RemoveAsync(Guid id, CancellationToken ct)
            => ActionResult(await mediator.Send(new RemoveCourseImport(id), ct));

        private IActionResult ActionResult(LibraryWriteStatus status) => status switch
        {
            LibraryWriteStatus.Saved => Accepted(),
            LibraryWriteStatus.Missing => NotFound(),
            LibraryWriteStatus.Changed => Conflict(),
            _ => throw new InvalidOperationException($"Unexpected import action status: {status}"),
        };

        private ObjectResult SourceError(Exception exception) => StatusCode(exception switch
        {
            HttpRequestException { StatusCode: HttpStatusCode.NotFound or HttpStatusCode.Gone } => StatusCodes.Status410Gone,
            HttpRequestException { StatusCode: HttpStatusCode.Locked } => StatusCodes.Status423Locked,
            InvalidDataException or JsonException or CultureNotFoundException
                or HttpRequestException { StatusCode: HttpStatusCode.Conflict } => StatusCodes.Status422UnprocessableEntity,
            OperationCanceledException => StatusCodes.Status504GatewayTimeout,
            _ => StatusCodes.Status502BadGateway,
        }, TransferFailure.Describe(exception));

        private static bool RemoteFailure(Exception exception, CancellationToken ct) => exception is
            HttpRequestException or InvalidDataException or IOException or JsonException or CultureNotFoundException
            || (exception is OperationCanceledException && !ct.IsCancellationRequested);
    }
}
