// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Lectory.Server.Handlers.Transfers;
using Lectory.Server.Models.Transfers;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;

namespace Lectory.Server.Services.Transfers
{
    internal class CourseTransferClient(TransferPeer peer, TransferTickets tickets, LectoryDbContext db, IMediator mediator, TransferOriginPolicy policy)
    {
        public async Task<TransferSource> ResolveAsync(TransferSource source, CancellationToken ct)
        {
            string hash = TransferTickets.Fingerprint(source.Token);
            bool local = tickets.ReadShare(source.Token).HasValue || await db.CourseExportClaims.AnyAsync(c => c.LinkHash == hash, ct);
            if (!local && source.Origin.Scheme != Uri.UriSchemeHttps && !policy.IsTrusted(source.Origin))
            {
                throw new HttpRequestException("The remote import origin requires HTTPS.");
            }
            return source with { Local = local };
        }

        public async Task<TransferSourceResponse> ReadAsync(TransferSource source, CancellationToken ct)
        {
            if (!source.Local)
            {
                return await peer.ReadAsync(source, ct);
            }

            Guid id = await AuthorizeAsync(source, ExportAction.Preview, ct);
            TransferManifest manifest = await mediator.Send(new ReadTransferManifest(id), ct) ?? throw Unavailable();
            TransferManifestValidation.Validate(manifest);
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(manifest, JsonSerializerOptions.Web);
            if (bytes.Length > TransferPeer.ManifestLimit)
            {
                throw new InvalidDataException("Course manifest is too large.");
            }
            return new(manifest, Convert.ToHexString(SHA256.HashData(bytes)));
        }

        public Task ClaimAsync(TransferSource source, CancellationToken ct) => source.Local
            ? AuthorizeAsync(source, ExportAction.Claim, ct) : peer.ClaimAsync(source, ct);

        public Task CompleteAsync(TransferSource source, CancellationToken ct) => source.Local
            ? AuthorizeAsync(source, ExportAction.Complete, ct) : peer.CompleteAsync(source, ct);

        public Task ReleaseAsync(TransferSource source, CancellationToken ct) => source.Local
            ? mediator.Send(new AuthorizeCourseExport(source.Token, source.Receiver ?? "", ExportAction.Release), ct)
            : peer.ReleaseAsync(source, ct);

        public async Task DownloadAsync(TransferSource source, TransferAsset asset, string destination,
            Func<long, CancellationToken, Task> progress, CancellationToken ct)
        {
            if (!source.Local)
            {
                await peer.DownloadAsync(source, asset, destination, progress, ct);
                return;
            }

            Guid course = await AuthorizeAsync(source, ExportAction.ReadFile, ct);
            ReadTransferAsset read = new(course, asset.Kind, asset.Id);
            TransferAssetFile? current = await mediator.Send(read, ct);
            if (current is null || current.Asset != asset)
            {
                throw new TransferSourceException(TransferFailureKind.SourceChanged, "Source file changed after preview.");
            }

            await using FileStream input = new(current.Path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
            await using FileStream output = new(destination, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read, 81920, useAsync: true);
            if (output.Length > asset.Size || input.Length != asset.Size)
            {
                throw new TransferSourceException(TransferFailureKind.SourceChanged, "Course file length changed.");
            }
            output.Position = input.Position = output.Length;
            await TransferPeer.CopyAsync(input, output, asset.Size, progress, ct);
            if ((await mediator.Send(read, ct))?.Asset != asset)
            {
                throw new TransferSourceException(TransferFailureKind.SourceChanged, "Source file changed during import.");
            }
        }

        private async Task<Guid> AuthorizeAsync(TransferSource source, ExportAction action, CancellationToken ct)
        {
            ExportAuthorization authorization = await mediator.Send(new AuthorizeCourseExport(source.Token, source.Receiver ?? "", action), ct);
            return authorization.CourseId ?? throw Unavailable(authorization.Denial);
        }

        private static HttpRequestException Unavailable(HttpStatusCode status = HttpStatusCode.NotFound) =>
            new("Course export unavailable.", null, status);
    }
}
