// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Dto;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        [Test]
        public async Task SubtitleImportDeduplicatesEquivalentTracksAndFollowsVideoRevision()
        {
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-subtitles-");
            using TestOpenIdProvider provider = new();
            try
            {
                string video = Path.Join(media.FullName, "lesson.mp4");
                await File.WriteAllBytesAsync(video, [1]);
                await using LectoryFactory factory = new(provider, media.FullName);
                using HttpClient admin = factory.CreateBrowser();
                await ConfigureOpenIdAsync(admin, allowRegistration: true);
                JsonElement session = await SessionAsync(admin);
                using HttpResponseMessage course = await SendAsync(admin, session, HttpMethod.Post,
                    "/api/library/categories", new { title = "Video course" });
                Guid categoryId = (await course.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                using HttpResponseMessage lesson = await SendAsync(admin, session, HttpMethod.Post,
                    "/api/library/lessons", new { categoryId, title = "Introduction", videoPath = "lesson.mp4" });
                Guid lessonId = (await lesson.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                string lessonUrl = $"/api/library/lessons/{lessonId}";
                string url = $"{lessonUrl}/subtitles";
                const string srt = "\uFEFF1\r\n00:00:00,100 --> 00:00:01,200\r\n<i>Привет</i> & мир\r\n\r\n"
                    + "2\r\n00:00:02,000 --> 00:00:03,000\r\nДо встречи\r\n";
                const string vtt = "WEBVTT\n\nNOTE Captions\n\nintro\n00:00.100 --> 00:01.200 align:start\nПривет &amp; мир\n\n"
                    + "00:02.000 --> 00:03.000\nДо встречи\n";

                using HttpClient anonymous = factory.CreateBrowser();
                using HttpResponseMessage privateList = await anonymous.GetAsync(url);
                Assert.That(privateList.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
                using HttpClient member = factory.CreateBrowser();
                await CompleteOpenIdAsync(member, provider, "subtitle-reader", "reader");
                using HttpResponseMessage forbidden = await UploadSubtitlesAsync(member, await SessionAsync(member),
                    url, "original.srt", "ru", srt);
                Assert.That(forbidden.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                using HttpResponseMessage invalid = await UploadSubtitlesAsync(admin, session, url,
                    "broken.vtt", "ru", "WEBVTT\n\n00:02.000 --> 00:01.000\nReversed\n");
                Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

                HttpResponseMessage[] concurrent = await Task.WhenAll(
                    UploadSubtitlesAsync(admin, session, url, "original.srt", "RU", srt),
                    UploadSubtitlesAsync(admin, session, url, "renamed.vtt", "ru", vtt));
                using HttpResponseMessage original = concurrent[0];
                using HttpResponseMessage equivalent = concurrent[1];
                Assert.That(concurrent.Select(response => response.StatusCode), Is.All.EqualTo(HttpStatusCode.NoContent));

                LessonSubtitleTrackDto[] tracks = (await member.GetFromJsonAsync<LessonSubtitleTrackDto[]>(url))!;
                LessonSubtitleTrackDto saved = tracks.Single();
                Assert.That(saved.Language, Is.EqualTo("ru"));
                Assert.That(saved.Name, Is.EqualTo("original").Or.EqualTo("renamed"));
                string trackUrl = $"{url}/{saved.Language}/{saved.Fingerprint}.vtt";
                using HttpResponseMessage privateTrack = await anonymous.GetAsync(trackUrl);
                Assert.That(privateTrack.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
                using HttpResponseMessage track = await member.GetAsync(trackUrl);
                Assert.That(track.Content.Headers.ContentType?.MediaType, Is.EqualTo("text/vtt"));
                Assert.That(await track.Content.ReadAsStringAsync(), Is.EqualTo("WEBVTT\n\n"
                    + "00:00:00.100 --> 00:00:01.200\nПривет &amp; мир\n\n"
                    + "00:00:02.000 --> 00:00:03.000\nДо встречи\n\n"));

                using HttpResponseMessage languageChange = await UploadSubtitlesAsync(admin, session, url, "translation.vtt", "en", vtt);
                using HttpResponseMessage anotherTrack = await UploadSubtitlesAsync(admin, session, url, "other.vtt", "ru",
                    vtt.Replace("До встречи", "Пока", StringComparison.Ordinal));
                Assert.That(languageChange.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(anotherTrack.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(await member.GetFromJsonAsync<LessonSubtitleTrackDto[]>(url), Has.Length.EqualTo(3));

                await File.WriteAllBytesAsync(video, [1, 2]);
                Assert.That(await member.GetFromJsonAsync<LessonSubtitleTrackDto[]>(url), Is.Empty);
                using HttpResponseMessage superseded = await member.GetAsync(trackUrl);
                Assert.That(superseded.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
                using HttpResponseMessage deleted = await SendAsync(admin, session, HttpMethod.Delete, lessonUrl);
                Assert.That(deleted.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            }
            finally
            {
                media.Delete(recursive: true);
            }
        }

        private static async Task<HttpResponseMessage> UploadSubtitlesAsync(HttpClient browser, JsonElement session,
            string url, string name, string language, string text)
        {
            using HttpRequestMessage request = new(HttpMethod.Post, url);
            request.Headers.Add("X-CSRF-Token", session.GetProperty("requestToken").GetString());
            MultipartFormDataContent form = new();
            form.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(text)), "file", name);
            form.Add(new StringContent(language), "language");
            request.Content = form;
            return await browser.SendAsync(request);
        }
    }
}
