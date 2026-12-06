// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Transfers;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;

namespace Lectory.Server.Services.Transfers
{
    internal class TransferPeer : IDisposable
    {
        internal const string ReceiverHeader = "X-Lectory-Import-Key";
        internal const string FileRevisionHeader = "X-Lectory-File-Revision";
        internal const string Route = "api/library/transfers/export";
        internal const int ManifestLimit = 32 * 1024 * 1024;
        private const int BufferSize = 128 * 1024;
        private static readonly TimeSpan InactivityLimit = TimeSpan.FromSeconds(45);
        private readonly HttpClient _client;

        public TransferPeer(TransferOriginPolicy policy)
        {
            _client = new HttpClient(new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                UseProxy = false,
                ActivityHeadersPropagator = null,
                ConnectTimeout = InactivityLimit,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                ConnectCallback = (context, ct) => ConnectAsync(policy, context, ct),
            }) { Timeout = InactivityLimit };
        }

        public async Task<TransferSourceResponse> ReadAsync(TransferSource source, CancellationToken ct)
        {
            using HttpRequestMessage request = Request(source, "manifest");
            using HttpResponseMessage response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength > ManifestLimit)
            {
                throw new InvalidDataException("Course manifest is too large.");
            }

            await using Stream input = await response.Content.ReadAsStreamAsync(ct);
            using MemoryStream output = new();
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(InactivityLimit);
            byte[] buffer = new byte[BufferSize];
            int read;
            while ((read = await input.ReadAsync(buffer, timeout.Token)) > 0)
            {
                if (output.Length + read > ManifestLimit)
                {
                    throw new InvalidDataException("Course manifest is too large.");
                }

                await output.WriteAsync(buffer.AsMemory(0, read), timeout.Token);
            }

            TransferManifest manifest = JsonSerializer.Deserialize<TransferManifest>(output.GetBuffer().AsSpan(0, (int)output.Length),
                JsonSerializerOptions.Web) ?? throw new InvalidDataException("Course manifest is missing.");
            TransferManifestValidation.Validate(manifest);
            string revision = Convert.ToHexString(SHA256.HashData(output.GetBuffer().AsSpan(0, (int)output.Length)));
            return new(manifest, revision);
        }

        public async Task DownloadAsync(TransferSource source, TransferAsset asset, string destination,
            Func<long, CancellationToken, Task> progress, CancellationToken ct)
        {
            await using FileStream file = new(destination, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read,
                BufferSize, useAsync: true);
            long offset = file.Length;
            if (offset == asset.Size)
            {
                return;
            }

            if (offset > asset.Size)
            {
                throw new InvalidDataException("Unexpected partial file length.");
            }

            using HttpRequestMessage request = Request(source, $"files/{asset.Kind}/{asset.Id:D}");
            EntityTagHeaderValue revision = new($"\"{asset.Revision}\"");
            request.Headers.IfMatch.Add(revision);
            request.Headers.AcceptEncoding.ParseAdd("identity");
            if (offset > 0)
            {
                request.Headers.Range = new RangeHeaderValue(offset, null);
            }

            using HttpResponseMessage response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();
            HttpContentHeaders headers = response.Content.Headers;
            bool rangeMatches = offset == 0
                ? response.StatusCode == HttpStatusCode.OK
                : response.StatusCode == HttpStatusCode.PartialContent && headers.ContentRange?.From == offset
                    && headers.ContentRange.To == asset.Size - 1 && headers.ContentRange.Length == asset.Size;
            if (!rangeMatches)
            {
                throw new TransferSourceException(TransferFailureKind.InvalidRange, "The source did not return the requested byte range.");
            }
            if (headers.ContentEncoding.Count != 0)
            {
                throw new TransferSourceException(TransferFailureKind.EncodedResponse, "The source returned an encoded response.");
            }
            if (headers.ContentLength is long length && length != asset.Size - offset)
            {
                throw new TransferSourceException(TransferFailureKind.InvalidLength, "Content-Length does not match the expected file size.");
            }
            bool matchesRevision = response.Headers.TryGetValues(FileRevisionHeader, out IEnumerable<string>? revisions)
                ? revisions.SequenceEqual([asset.Revision], StringComparer.Ordinal)
                : revision.Equals(response.Headers.ETag);
            if (!matchesRevision)
            {
                throw new TransferSourceException(TransferFailureKind.InvalidRevision, "The source returned a missing or unexpected file revision.");
            }
            file.Position = offset;
            await using Stream input = await response.Content.ReadAsStreamAsync(ct);
            await CopyAsync(input, file, asset.Size, progress, ct);
        }

        internal static async Task CopyAsync(Stream input, FileStream file, long size, Func<long, CancellationToken, Task> progress,
            CancellationToken ct)
        {
            byte[] buffer = new byte[BufferSize + 1];
            long checkpoint = file.Position;
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            while (file.Position < size)
            {
                timeout.CancelAfter(InactivityLimit);
                int read = await input.ReadAsync(buffer.AsMemory(0, (int)Math.Min(BufferSize, size - file.Position)), timeout.Token);
                if (read == 0)
                {
                    throw new EndOfStreamException("Course download was interrupted.");
                }
                if (file.Position + read == size)
                {
                    timeout.CancelAfter(InactivityLimit);
                    if (await input.ReadAsync(buffer.AsMemory(read, 1), timeout.Token) != 0)
                    {
                        throw new TransferSourceException(TransferFailureKind.InvalidLength, "The source returned more bytes than expected.");
                    }
                }
                timeout.CancelAfter(Timeout.InfiniteTimeSpan);

                await file.WriteAsync(buffer.AsMemory(0, read), ct);
                if (file.Position - checkpoint >= 8 * 1024 * 1024)
                {
                    checkpoint = file.Position;
                    await progress(checkpoint, ct);
                }
            }

            await file.FlushAsync(ct);
            await progress(file.Position, ct);
        }

        public Task ClaimAsync(TransferSource source, CancellationToken ct) => PostAsync(source, "claim", ct);

        public Task CompleteAsync(TransferSource source, CancellationToken ct) => PostAsync(source, "complete", ct);

        public Task ReleaseAsync(TransferSource source, CancellationToken ct) => PostAsync(source, "release", ct);

        private async Task PostAsync(TransferSource source, string action, CancellationToken ct)
        {
            using HttpRequestMessage request = Request(source, action, HttpMethod.Post);
            using HttpResponseMessage response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();
            if (response.StatusCode != HttpStatusCode.NoContent)
            {
                throw new InvalidDataException("Unexpected course export acknowledgement.");
            }
        }

        private static HttpRequestMessage Request(TransferSource source, string suffix, HttpMethod? method = null)
        {
            HttpRequestMessage request = new(method ?? HttpMethod.Get, new Uri(source.Origin, $"{Route}/{suffix}"))
            {
                Version = HttpVersion.Version11,
                VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", source.Token);
            if (source.Receiver is not null)
            {
                request.Headers.Add(ReceiverHeader, source.Receiver);
            }

            return request;
        }

        private static async ValueTask<Stream> ConnectAsync(TransferOriginPolicy policy,
            SocketsHttpConnectionContext context, CancellationToken ct)
        {
            Uri requestUri = context.InitialRequestMessage.RequestUri!;
            DnsEndPoint endpoint = context.DnsEndPoint;
            IPAddress[] addresses;
            try
            {
                addresses = await Dns.GetHostAddressesAsync(endpoint.Host, ct);
            }
            catch (SocketException exception) when (exception.SocketErrorCode is SocketError.HostNotFound or SocketError.NoData or SocketError.TryAgain)
            {
                throw new HttpRequestException(HttpRequestError.NameResolutionError, "Unable to resolve the import origin.", exception);
            }
            if (!policy.IsTrusted(requestUri))
            {
                addresses = addresses.Where(TransferOriginPolicy.IsPublic).ToArray();
            }

            if (addresses.Length == 0)
            {
                throw new HttpRequestException("The import origin has no permitted address.");
            }

            Socket socket = new(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(addresses, endpoint.Port, ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        public void Dispose() => _client.Dispose();
    }
}
