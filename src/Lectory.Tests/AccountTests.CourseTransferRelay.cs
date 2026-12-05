// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using System.Collections.Concurrent;
using System.Net;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        private static async Task RelayCourseExportAsync(HttpContext context, HttpClient source, ConcurrentQueue<string> resumed,
            Func<bool> interruptVideo, Func<bool> loseCompletion)
        {
            using HttpRequestMessage request = new(new HttpMethod(context.Request.Method), context.Request.Path.ToString());
            foreach (string name in new[] { "Authorization", "If-Match", "Range", "X-Lectory-Import-Key" })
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

            context.Response.StatusCode = (int)response.StatusCode;
            foreach (KeyValuePair<string, IEnumerable<string>> header in response.Headers.Concat(response.Content.Headers))
            {
                if (header.Key is not ("Connection" or "Transfer-Encoding"))
                {
                    context.Response.Headers[header.Key] = header.Value.ToArray();
                }
            }

            if (response.StatusCode == HttpStatusCode.PartialContent)
            {
                resumed.Enqueue(context.Request.Headers.Range.ToString());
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

            await body.CopyToAsync(context.Response.Body, context.RequestAborted);
        }
    }
}
