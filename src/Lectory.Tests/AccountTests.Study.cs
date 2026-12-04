// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Dto;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        [Test]
        public async Task WatchHistoryAndNotesArePersonalAndSurviveReopeningALesson()
        {
            using TestOpenIdProvider provider = new();
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-study-");
            try
            {
                await File.WriteAllBytesAsync(Path.Combine(media.FullName, "ink.mp4"), [1]);
                await File.WriteAllBytesAsync(Path.Combine(media.FullName, "new.mp4"), [2]);
                await using LectoryFactory factory = new(provider, media.FullName);
                using HttpClient admin = factory.CreateBrowser();
                await ConfigureOpenIdAsync(admin, allowRegistration: true);
                JsonElement owner = await SessionAsync(admin);
                using HttpResponseMessage course = await SendAsync(admin, owner, HttpMethod.Post, "/api/library/categories", new { title = "Course" });
                Guid categoryId = (await course.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                using HttpResponseMessage lesson = await SendAsync(admin, owner, HttpMethod.Post, "/api/library/lessons",
                    new { categoryId, title = "Lesson", videoPath = "ink.mp4" });
                Guid id = (await lesson.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                string url = $"/api/library/lessons/{id}";
                using HttpClient member = factory.CreateBrowser();
                await CompleteOpenIdAsync(member, provider, "study-reader", "reader");
                JsonElement viewer = await SessionAsync(member);
                PlaybackDto initial = (await member.GetFromJsonAsync<PlaybackDto>(url + "/playback"))!;
                Task<HttpResponseMessage> Watch(long position, params long[] watched) => SendAsync(member, viewer, HttpMethod.Put,
                    url + "/playback", new { initial.VideoKey, positionMs = position, durationMs = 10000, watched });
                using HttpResponseMessage invalid = await Watch(0, 1000, 10001);
                Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                HttpResponseMessage[] concurrent = await Task.WhenAll(Watch(2000, 0, 2000), Watch(8000, 7000, 8000));
                foreach (HttpResponseMessage response in concurrent)
                {
                    using (response) { Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent)); }
                }
                using HttpResponseMessage repeat = await Watch(9500, 0, 2000);
                PlaybackDto saved = (await member.GetFromJsonAsync<PlaybackDto>(url + "/playback"))!;
                Assert.That(saved.Percent, Is.EqualTo(30));
                Assert.That(saved.PositionMs, Is.EqualTo(9500));
                Assert.That(await admin.GetFromJsonAsync<LessonProgressDto[]>("/api/library/progress"), Is.Empty);
                using HttpResponseMessage complete = await Watch(9000, 0, 9000);
                Assert.That((await member.GetFromJsonAsync<LessonProgressDto[]>("/api/library/progress"))!.Single().Percent, Is.EqualTo(100));

                string notes = url + "/notes";
                string note = notes + "/" + Guid.NewGuid();
                using HttpResponseMessage created = await SendAsync(member, viewer, HttpMethod.Put, note, new { text = "  My idea  ", atMs = 3200 });
                Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                LessonNoteDto first = (await member.GetFromJsonAsync<LessonNoteDto[]>(notes))!.Single();
                Assert.That(first.Text, Is.EqualTo("My idea"));
                Assert.That(first.AtMs, Is.EqualTo(3200));
                Assert.That(await admin.GetFromJsonAsync<LessonNoteDto[]>(notes), Is.Empty);
                using HttpResponseMessage denied = await SendAsync(admin, owner, HttpMethod.Delete, note + "?revision=" + first.Revision);
                Assert.That(denied.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
                using HttpResponseMessage edit = await SendAsync(member, viewer, HttpMethod.Put, note, new { text = "Second draft", first.AtMs, first.Revision });
                Assert.That(edit.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                using HttpResponseMessage stale = await SendAsync(member, viewer, HttpMethod.Delete, note + "?revision=" + first.Revision);
                Assert.That(stale.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));

                using HttpResponseMessage replace = await SendAsync(admin, owner, HttpMethod.Put, url, new { categoryId, title = "Lesson", videoPath = "new.mp4" });
                Assert.That(replace.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                using HttpResponseMessage oldVideo = await Watch(10000, 0, 10000);
                Assert.That(oldVideo.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
                Assert.That(await member.GetFromJsonAsync<LessonProgressDto[]>("/api/library/progress"), Is.Empty);
                Assert.That((await member.GetFromJsonAsync<LessonNoteDto[]>(notes))!.Single().Text, Is.EqualTo("Second draft"));
                using HttpResponseMessage delete = await SendAsync(admin, owner, HttpMethod.Delete, url);
                Assert.That(delete.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            }
            finally { media.Delete(recursive: true); }
        }
    }
}
