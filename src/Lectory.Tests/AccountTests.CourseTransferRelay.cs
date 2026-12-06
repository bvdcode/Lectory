// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using System.Collections.Concurrent;
using System.Net;
using NUnit.Framework;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        private const int OversizedChunkedCover = 1;
        private const int OversizedDeclaredCover = 2;
        private const int WrongCoverRevision = 3;
        private const string FileRevisionHeader = "X-Lectory-File-Revision";

        private static async Task RelayCourseExportAsync(HttpContext context, HttpClient source, ConcurrentQueue<string> resumed,
            Func<bool> interruptVideo, Func<bool> loseCompletion, int coverFault)
        {
            using HttpRequestMessage request = new(new HttpMethod(context.Request.Method), context.Request.Path.ToString());
            foreach (string name in new[] { "Accept-Encoding", "Authorization", "If-Match", "Range", "X-Lectory-Import-Key" })
            {
                if (context.Request.Headers.TryGetValue(name, out StringValues values))
                {
                    request.Headers.TryAddWithoutValidation(name, values.AsEnumerable());
                }
            }

            using HttpResponseMessage response = await source.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
            if (context.Request.Path.Value!.EndsWith("/complete", StringComparison.Ordinal) && response.IsSuccessStatusCode && loseCompletion())
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return;
            }

            bool cover = context.Request.Path.Value!.Contains("/files/Cover/", StringComparison.Ordinal);
            bool attachment = context.Request.Path.Value!.Contains("/files/Attachment/", StringComparison.Ordinal);
            bool resumedDownload = response.StatusCode == HttpStatusCode.PartialContent;
            if (cover && response.IsSuccessStatusCode)
            {
                Assert.That(request.Headers.AcceptEncoding.Select(value => value.Value), Is.EqualTo(new[] { "identity" }));
                Assert.That(response.Headers.CacheControl?.NoTransform, Is.True);
            }

            context.Response.StatusCode = (int)response.StatusCode;
            foreach (KeyValuePair<string, IEnumerable<string>> header in response.Headers.Concat(response.Content.Headers))
            {
                if (header.Key is not ("Connection" or "Transfer-Encoding") &&
                    (header.Key != "Content-Length" || (!cover && !resumedDownload)) &&
                    (header.Key != "ETag" || ((!cover || coverFault == WrongCoverRevision) && !resumedDownload)) &&
                    (header.Key != FileRevisionHeader || !attachment))
                {
                    context.Response.Headers[header.Key] = header.Value.ToArray();
                }
            }

            if (resumedDownload)
            {
                resumed.Enqueue(context.Request.Headers.Range.ToString());
                context.Response.Headers.ETag = "W/\"proxy-variant\"";
            }
            if (cover && coverFault == WrongCoverRevision)
            {
                context.Response.Headers[FileRevisionHeader] = new string('0', 64);
            }

            await using Stream body = await response.Content.ReadAsStreamAsync(context.RequestAborted);
            if (response.StatusCode == HttpStatusCode.OK && context.Request.Path.Value!.Contains("/files/Video/", StringComparison.Ordinal)
                && interruptVideo())
            {
                byte[] first = new byte[64];
                await body.ReadExactlyAsync(first, context.RequestAborted);
                await context.Response.Body.WriteAsync(first, context.RequestAborted);
                await context.Response.Body.FlushAsync(context.RequestAborted);
                await Task.Delay(100, context.RequestAborted);
                context.Abort();
                return;
            }

            if (cover && coverFault == OversizedDeclaredCover)
            {
                context.Response.ContentLength = response.Content.Headers.ContentLength!.Value + 1;
            }
            await body.CopyToAsync(context.Response.Body, context.RequestAborted);
            if (cover && coverFault is OversizedChunkedCover or OversizedDeclaredCover)
            {
                await context.Response.Body.WriteAsync(new byte[1], context.RequestAborted);
            }
        }
    }
}
