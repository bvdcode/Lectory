// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Lectory.Server.Handlers.Transfers;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services.Transfers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Lectory.Server.Controllers
{
    [ApiController]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Route(TransferPeer.Route)]
    public class CourseExportController(IMediator mediator, ILogger<CourseExportController> logger) : ControllerBase
    {
        [HttpGet("manifest")]
        public async Task<IActionResult> ManifestAsync(CancellationToken ct)
        {
            ExportAuthorization authorization = await AuthorizeAsync(ExportAction.Preview, ct);
            if (authorization.CourseId is not Guid id)
            {
                return StatusCode((int)authorization.Denial);
            }

            try
            {
                TransferManifest? manifest = await mediator.Send(new ReadTransferManifest(id), ct);
                return manifest is null ? NotFound() : Ok(manifest);
            }
            catch (Exception exception) when (exception is InvalidDataException or IOException)
            {
                logger.LogWarning(exception, "Could not export course {CourseId}", id);
                return Conflict();
            }
        }

        [HttpGet("files/{kind}/{id:guid}")]
        public async Task<IActionResult> FileAsync(TransferFileKind kind, Guid id, CancellationToken ct)
        {
            ExportAuthorization authorization = await AuthorizeAsync(ExportAction.ReadFile, ct);
            if (authorization.CourseId is not Guid courseId)
            {
                return StatusCode((int)authorization.Denial);
            }
            if (await mediator.Send(new ReadTransferAsset(courseId, kind, id), ct) is not TransferAssetFile file)
            {
                return NotFound();
            }

            Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue { NoCache = true, NoStore = true, NoTransform = true };
            Response.Headers.XContentTypeOptions = "nosniff";
            Response.Headers[TransferPeer.FileRevisionHeader] = file.Asset.Revision;
            return PhysicalFile(file.Path, "application/octet-stream",
                lastModified: null, entityTag: new EntityTagHeaderValue($"\"{file.Asset.Revision}\""), enableRangeProcessing: true);
        }

        [HttpPost("claim")]
        public Task<IActionResult> ClaimAsync(CancellationToken ct) => ChangeClaimAsync(ExportAction.Claim, ct);

        [HttpPost("complete")]
        public Task<IActionResult> CompleteAsync(CancellationToken ct) => ChangeClaimAsync(ExportAction.Complete, ct);

        [HttpPost("release")]
        public async Task<IActionResult> ReleaseAsync(CancellationToken ct)
        {
            await AuthorizeAsync(ExportAction.Release, ct);
            return NoContent();
        }

        private async Task<IActionResult> ChangeClaimAsync(ExportAction action, CancellationToken ct)
        {
            ExportAuthorization authorization = await AuthorizeAsync(action, ct);
            return authorization.CourseId is null ? StatusCode((int)authorization.Denial) : NoContent();
        }

        private Task<ExportAuthorization> AuthorizeAsync(ExportAction action, CancellationToken ct)
        {
            string header = Request.Headers.Authorization.ToString();
            const string prefix = "Bearer ";
            return header.Length is > 7 and <= 520 && header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                ? mediator.Send(new AuthorizeCourseExport(header[prefix.Length..], Request.Headers[TransferPeer.ReceiverHeader].ToString(), action), ct)
                : Task.FromResult(new ExportAuthorization());
        }
    }
}
