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
            if (await AuthorizeAsync(ExportAction.Preview, ct) is not Guid id)
            {
                return NotFound();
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
            if (await AuthorizeAsync(ExportAction.ReadFile, ct) is not Guid courseId
                || await mediator.Send(new ReadTransferAsset(courseId, kind, id), ct) is not TransferAssetFile file)
            {
                return NotFound();
            }

            Response.Headers.XContentTypeOptions = "nosniff";
            return PhysicalFile(file.Path, "application/octet-stream",
                lastModified: null, entityTag: new EntityTagHeaderValue($"\"{file.Asset.Revision}\""), enableRangeProcessing: true);
        }

        [HttpPost("claim")]
        public async Task<IActionResult> ClaimAsync(CancellationToken ct) =>
            await AuthorizeAsync(ExportAction.Claim, ct) is null ? NotFound() : NoContent();

        [HttpPost("complete")]
        public async Task<IActionResult> CompleteAsync(CancellationToken ct) =>
            await AuthorizeAsync(ExportAction.Complete, ct) is null ? NotFound() : NoContent();

        private Task<Guid?> AuthorizeAsync(ExportAction action, CancellationToken ct)
        {
            string header = Request.Headers.Authorization.ToString();
            const string prefix = "Bearer ";
            return header.Length is > 7 and <= 520 && header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                ? mediator.Send(new AuthorizeCourseExport(header[prefix.Length..], Request.Headers[TransferPeer.ReceiverHeader].ToString(), action), ct)
                : Task.FromResult<Guid?>(null);
        }
    }
}
