// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using System.Net;
using System.Net.Http.Headers;
using BrowserSubscription = Lib.Net.Http.WebPush.PushSubscription;

namespace Lectory.Server.Notifications
{
    internal class WebPushSender(HttpClient http, ILogger<WebPushSender> logger, IConfiguration config)
    {
        private const int MaxAttempts = 3;
        private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(5);

        public async Task<PushSendResult> SendAsync(Database.PushSubscription target, string payload, string topic, DateTime expiresAt,
            string publicKey, string privateKey, CancellationToken ct)
        {
            BrowserSubscription browser = new() { Endpoint = target.Endpoint };
            browser.SetKey(PushEncryptionKeyName.P256DH, target.PublicKey);
            browser.SetKey(PushEncryptionKeyName.Auth, target.AuthSecret);
            using VapidAuthentication auth = new(publicKey, privateKey)
            {
                Subject = config["LECTORY_PUSH_CONTACT"] ?? "https://github.com/bvdcode/Lectory",
            };
            PushServiceClient client = new(http) { AutoRetryAfter = false };
            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                int ttl = (int)(expiresAt - DateTime.UtcNow).TotalSeconds;
                if (ttl <= 0)
                {
                    break;
                }
                TimeSpan delay = TimeSpan.FromSeconds(1 << (attempt - 1));
                try
                {
                    PushMessage message = new(payload) { TimeToLive = ttl, Topic = topic };
                    await client.RequestPushMessageDeliveryAsync(browser, message, auth, ct);
                    return PushSendResult.Accepted;
                }
                catch (PushServiceClientException ex)
                {
                    if (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
                    {
                        return PushSendResult.SubscriptionExpired;
                    }
                    logger.LogWarning("Web Push returned HTTP {Status} on attempt {Attempt}", (int)ex.StatusCode, attempt);
                    if (ex.StatusCode is not (HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests)
                        && (int)ex.StatusCode < 500)
                    {
                        break;
                    }
                    RetryConditionHeaderValue? retryAfter = ex.Headers?.RetryAfter;
                    TimeSpan? minimumDelay = retryAfter?.Delta ?? (retryAfter?.Date - DateTimeOffset.UtcNow);
                    if (minimumDelay > delay)
                    {
                        delay = minimumDelay.Value;
                    }
                }
                catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException && !ct.IsCancellationRequested)
                {
                    logger.LogWarning("Web Push transport failed on attempt {Attempt} ({ErrorType})", attempt, ex.GetType().Name);
                }
                if (attempt == MaxAttempts || delay > MaxRetryDelay)
                {
                    break;
                }
                await Task.Delay(delay, ct);
            }
            return PushSendResult.Unsent;
        }
    }
}
