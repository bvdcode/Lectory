// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Dto;
using Lectory.Server.Models.Requests;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml.Linq;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        [Test]
        public async Task TextLessonUsesMarkdownAndCountsOnlyForTheReader()
        {
            using TestOpenIdProvider provider = new();
            await using LectoryFactory factory = new(provider);
            using HttpClient admin = factory.CreateBrowser();
            await ConfigureOpenIdAsync(admin, allowRegistration: true);
            JsonElement session = await SessionAsync(admin);
            const string root = "/api/library";
            using HttpResponseMessage course = await SendAsync(admin, session, HttpMethod.Post, root + "/categories", new { title = "Reading" });
            Guid categoryId = await ResultIdAsync(course);
            using HttpResponseMessage invalid = await SendAsync(admin, session, HttpMethod.Post, root + "/lessons",
                new { categoryId, title = "Empty", description = "   " });
            Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            const string description = "## Read this first\n\nLesson material";
            using HttpResponseMessage created = await SendAsync(admin, session, HttpMethod.Post, root + "/lessons",
                new { categoryId, title = "Reading assignment", description });
            Guid id = await ResultIdAsync(created);
            string url = $"{root}/lessons/{id}";

            using HttpClient reader = factory.CreateBrowser();
            await CompleteOpenIdAsync(reader, provider, "markdown-reader", "reader");
            JsonElement readerSession = await SessionAsync(reader);
            LessonDto lesson = (await reader.GetFromJsonAsync<LessonDto>(url))!;
            Assert.That(lesson.IsText, Is.True);
            Assert.That(lesson.IsAudio, Is.False);
            Assert.That(lesson.Description, Is.EqualTo(description));
            using HttpResponseMessage noFile = await reader.GetAsync(url + "/video");
            Assert.That(noFile.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(noFile.Headers.GetValues("X-Lectory-Media-Error").Single(), Is.EqualTo("MediaNotAttached"));
            string playback = url + "/playback";
            PlaybackDto reading = (await reader.GetFromJsonAsync<PlaybackDto>(playback))!;
            long duration = reading.ReadingDurationMs!.Value;
            Assert.That(duration, Is.EqualTo(5000));
            Assert.That(reading.Percent, Is.Zero);
            Assert.That(await reader.GetFromJsonAsync<LessonProgressDto[]>(root + "/progress"), Is.Empty);
            PlaybackInput half = new(reading.VideoKey, duration / 2, duration, []);
            using HttpResponseMessage partial = await SendAsync(reader, readerSession, HttpMethod.Put, playback, half);
            partial.EnsureSuccessStatusCode();
            using HttpResponseMessage older = await SendAsync(reader, readerSession, HttpMethod.Put, playback,
                half with { PositionMs = duration / 4 });
            older.EnsureSuccessStatusCode();
            PlaybackDto resumed = (await reader.GetFromJsonAsync<PlaybackDto>(playback))!;
            Assert.That(resumed.PositionMs, Is.EqualTo(duration / 2));
            Assert.That(resumed.Percent, Is.EqualTo(50));
            Assert.That((await reader.GetFromJsonAsync<LessonProgressDto[]>(root + "/progress"))!.Single().Percent, Is.EqualTo(50));
            using HttpResponseMessage nearlyFinished = await SendAsync(reader, readerSession, HttpMethod.Put, playback,
                half with { PositionMs = duration * 9 / 10 });
            nearlyFinished.EnsureSuccessStatusCode();
            Assert.That((await reader.GetFromJsonAsync<PlaybackDto>(playback))!.Percent, Is.EqualTo(90));
            using HttpResponseMessage finished = await SendAsync(reader, readerSession, HttpMethod.Put, playback,
                half with { PositionMs = duration });
            finished.EnsureSuccessStatusCode();
            Assert.That((await reader.GetFromJsonAsync<LessonProgressDto[]>(root + "/progress"))!.Single().Percent, Is.EqualTo(100));

            using HttpResponseMessage edited = await SendAsync(admin, session, HttpMethod.Put, url,
                new { categoryId, title = "Reading assignment", description = new string('я', 1500) });
            edited.EnsureSuccessStatusCode();
            PlaybackDto extended = (await reader.GetFromJsonAsync<PlaybackDto>(playback))!;
            Assert.That(extended.ReadingDurationMs, Is.EqualTo(90000));
            Assert.That(extended.Percent, Is.EqualTo(100));
            using HttpResponseMessage reset = await SendAsync(reader, readerSession, HttpMethod.Delete, root + "/progress");
            reset.EnsureSuccessStatusCode();
            PlaybackInput extendedHalf = new(extended.VideoKey, 45000, 90000, []);
            using HttpResponseMessage stale = await SendAsync(reader, readerSession, HttpMethod.Put, playback, extendedHalf);
            Assert.That(stale.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(await reader.GetFromJsonAsync<LessonProgressDto[]>(root + "/progress"), Is.Empty);
            PlaybackDto resetReading = (await reader.GetFromJsonAsync<PlaybackDto>(playback))!;
            using HttpResponseMessage startedAgain = await SendAsync(reader, readerSession, HttpMethod.Put, playback,
                extendedHalf with { VideoKey = resetReading.VideoKey });
            startedAgain.EnsureSuccessStatusCode();
            using HttpResponseMessage marked = await SendAsync(reader, readerSession, HttpMethod.Put, url + "/read");
            marked.EnsureSuccessStatusCode();
            using HttpResponseMessage replay = await SendAsync(reader, readerSession, HttpMethod.Put, url + "/read");
            replay.EnsureSuccessStatusCode();
            LessonProgressDto progress = (await reader.GetFromJsonAsync<LessonProgressDto[]>(root + "/progress"))!.Single();
            Assert.That(progress.LessonId, Is.EqualTo(id));
            Assert.That(progress.Percent, Is.EqualTo(100));
            Assert.That((await reader.GetFromJsonAsync<PlaybackDto>(playback))!.Percent, Is.EqualTo(100));
            Assert.That(await admin.GetFromJsonAsync<LessonProgressDto[]>(root + "/progress"), Is.Empty);
        }

        [Test]
        public async Task AudioLessonAcceptsAacM4aAndCachesItsWaveform()
        {
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-audio-");
            try
            {
                await using LectoryFactory factory = new(mediaRoot: media.FullName);
                using HttpClient admin = factory.CreateBrowser();
                using HttpResponseMessage setup = await SendAsync(admin, await SessionAsync(admin), HttpMethod.Post,
                    "/api/auth/setup", new { username = "admin", password = Password });
                setup.EnsureSuccessStatusCode();
                JsonElement session = await SessionAsync(admin);
                const string root = "/api/library";
                using HttpResponseMessage course = await SendAsync(admin, session, HttpMethod.Post, root + "/categories", new { title = "Listening" });
                Guid categoryId = await ResultIdAsync(course);
                Guid id = Guid.NewGuid();
                string fixtures = Path.Combine(TestContext.CurrentContext.TestDirectory, "Media");
                byte[] audio = await File.ReadAllBytesAsync(Path.Combine(fixtures, "audio.m4a"));
                string upload = $"{root}/categories/{categoryId}/uploads/{id}/{audio.Length}/m4a";
                using HttpResponseMessage part = await UploadBytesAsync(admin, session, upload, 0, audio[..8192]);
                part.EnsureSuccessStatusCode();
                using HttpResponseMessage tail = await UploadBytesAsync(admin, session, upload, 8192, audio[8192..]);
                tail.EnsureSuccessStatusCode();
                using HttpResponseMessage published = await SendAsync(admin, session, HttpMethod.Post, upload, new { title = "Listening exercise" });
                published.EnsureSuccessStatusCode();
                string lesson = $"{root}/lessons/{id}";
                LessonDto info = (await admin.GetFromJsonAsync<LessonDto>(lesson))!;
                Assert.That(info.IsAudio, Is.True);
                Assert.That(info.IsText, Is.False);

                using HttpRequestMessage request = new(HttpMethod.Get, lesson + "/video");
                request.Headers.Range = new RangeHeaderValue(3, 7);
                using HttpResponseMessage response = await admin.SendAsync(request);
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.PartialContent));
                Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("audio/mp4"));
                Assert.That(await response.Content.ReadAsByteArrayAsync(), Is.EqualTo(audio[3..8]));

                using HttpResponseMessage preview = await admin.GetAsync(lesson + "/preview");
                preview.EnsureSuccessStatusCode();
                Assert.That(preview.Content.Headers.ContentType?.MediaType, Is.EqualTo("image/svg+xml"));
                string wave = await preview.Content.ReadAsStringAsync();
                XDocument document = XDocument.Parse(wave);
                string[] bars = document.Descendants(XName.Get("path", "http://www.w3.org/2000/svg"))
                    .Select(bar => bar.Attribute("d")!.Value.Split(' ')[1]).ToArray();
                Assert.That(bars, Has.Length.EqualTo(20));
                Assert.That(bars.Distinct().Count(), Is.GreaterThan(5));
                Assert.That(await admin.GetStringAsync(lesson + "/preview?poster=true"), Is.EqualTo(wave));
                string previewRoot = Path.Combine(media.FullName, "previews");
                Assert.That(Directory.GetFiles(previewRoot, "*.wave.svg"), Has.Length.EqualTo(1));

                byte[] video = await File.ReadAllBytesAsync(Path.Combine(fixtures, "lesson.mp4"));
                string mislabeled = $"{root}/categories/{categoryId}/uploads/{Guid.NewGuid()}/{video.Length}/m4a";
                using HttpResponseMessage sent = await UploadBytesAsync(admin, session, mislabeled, 0, video);
                sent.EnsureSuccessStatusCode();
                using HttpResponseMessage rejected = await SendAsync(admin, session, HttpMethod.Post, mislabeled, new { title = "Mislabeled video" });
                Assert.That(rejected.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
                Assert.That((await rejected.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("reason").GetString(),
                    Is.EqualTo("InvalidAudioTracks"));
                using HttpResponseMessage removed = await SendAsync(admin, session, HttpMethod.Delete, lesson);
                removed.EnsureSuccessStatusCode();
                Assert.That(Directory.GetFiles(previewRoot, "*.wave.svg"), Is.Empty);
            }
            finally
            {
                media.Delete(recursive: true);
            }
        }
    }
}
