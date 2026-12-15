// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        [Test]
        public async Task WhisperSettingsAndLogAreAdministratorOnly()
        {
            using TestOpenIdProvider provider = new();
            await using LectoryFactory factory = new(provider);
            using HttpClient admin = factory.CreateBrowser();
            using HttpClient guest = factory.CreateBrowser();
            await ConfigureOpenIdAsync(admin, allowRegistration: true);
            JsonElement adminSession = await SessionAsync(admin);
            using HttpClient member = factory.CreateBrowser();
            await CompleteOpenIdAsync(member, provider, "whisper-reader", "reader");
            JsonElement memberSession = await SessionAsync(member);
            const string url = "/api/admin/whisper";
            string retry = $"{url}/log/{Guid.NewGuid()}/retry";
            var retryBody = new { at = DateTime.UtcNow, language = "ru" };

            WhisperSettings defaults = (await admin.GetFromJsonAsync<WhisperSettings>(url))!;
            Assert.That(defaults.Url, Is.Empty);
            Assert.That(defaults.BatchSize, Is.EqualTo(100));
            Assert.That(await admin.GetFromJsonAsync<WhisperLogEntry[]>(url + "/log"), Is.Empty);
            Assert.That(await admin.GetFromJsonAsync<string[]>(url + "/languages"), Does.Contain("ru").And.Contain("he"));
            using HttpResponseMessage anonymous = await guest.GetAsync(url);
            using HttpResponseMessage forbiddenLanguages = await member.GetAsync(url + "/languages");
            using HttpResponseMessage anonymousRetry = await guest.PostAsJsonAsync(retry, retryBody);
            using HttpResponseMessage forbiddenRetry = await SendAsync(member, memberSession, HttpMethod.Post, retry, retryBody);
            using HttpResponseMessage unprotectedRetry = await admin.PostAsJsonAsync(retry, retryBody);
            using HttpResponseMessage forbiddenLog = await member.GetAsync(url + "/log");
            using HttpResponseMessage forbiddenModels = await SendAsync(member, memberSession, HttpMethod.Post, url + "/models",
                new { url = "http://whisper:8000" });
            using HttpResponseMessage anonymousRun = await guest.PostAsync(url + "/run", null);
            using HttpResponseMessage forbiddenRun = await SendAsync(member, memberSession, HttpMethod.Post, url + "/run");
            using HttpResponseMessage unprotectedRun = await admin.PostAsync(url + "/run", null);
            Assert.That(anonymous.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(forbiddenLanguages.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(anonymousRetry.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(forbiddenRetry.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(unprotectedRetry.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(forbiddenLog.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(forbiddenModels.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(anonymousRun.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(forbiddenRun.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(unprotectedRun.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

            using HttpResponseMessage invalidEndpoint = await SendAsync(admin, adminSession, HttpMethod.Put, url, defaults with { Url = "file:///media" });
            using HttpResponseMessage invalidBatch = await SendAsync(admin, adminSession, HttpMethod.Put, url, defaults with { BatchSize = 101 });
            using HttpResponseMessage invalidList = await SendAsync(admin, adminSession, HttpMethod.Post, url + "/models",
                new { url = "https://user:password@whisper" });
            Assert.That(invalidEndpoint.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(invalidBatch.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(invalidList.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

            WhisperSettings configured = new("http://whisper:8000", "small", "Course vocabulary", 12);
            using HttpResponseMessage saved = await SendAsync(admin, adminSession, HttpMethod.Put, url, configured);
            Assert.That(saved.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await admin.GetFromJsonAsync<WhisperSettings>(url), Is.EqualTo(configured));
            using HttpResponseMessage queued = await SendAsync(admin, adminSession, HttpMethod.Post, url + "/run");
            Assert.That(queued.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            using HttpResponseMessage disabled = await SendAsync(admin, adminSession, HttpMethod.Put, url, configured with { Url = "" });
            Assert.That(disabled.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That((await admin.GetFromJsonAsync<WhisperSettings>(url))!.Url, Is.Empty);
        }
    }
}
