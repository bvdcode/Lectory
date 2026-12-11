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
                using HttpResponseMessage course = await SendAsync(admin, owner, HttpMethod.Post, "/api/library/categories", new { title = "Course", authorName = "Purple School", description = "Applied painting" });
                Guid categoryId = (await course.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                using HttpResponseMessage lesson = await SendAsync(admin, owner, HttpMethod.Post, "/api/library/lessons",
                    new { categoryId, title = "Lesson", description = "Brush technique at 100% opacity", videoPath = "ink.mp4" });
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
                const string search = "/api/library/search?q=";
                LibrarySearchHitDto personal = (await member.GetFromJsonAsync<LibrarySearchHitDto[]>(search + "IDEA"))!.Single();
                Assert.That(personal.NoteId, Is.EqualTo(first.Id));
                Assert.That(personal.LessonId, Is.EqualTo(id));
                Assert.That(await admin.GetFromJsonAsync<LibrarySearchHitDto[]>(search + "IDEA"), Is.Empty);
                Assert.That((await member.GetFromJsonAsync<LibrarySearchHitDto[]>(search + "purple"))!.Single().CourseId, Is.EqualTo(categoryId));
                Assert.That((await member.GetFromJsonAsync<LibrarySearchHitDto[]>(search + "painting"))!.Single().CourseId, Is.EqualTo(categoryId));
                Assert.That((await member.GetFromJsonAsync<LibrarySearchHitDto[]>(search + "brush"))!.Single().LessonId, Is.EqualTo(id));
                Assert.That((await member.GetFromJsonAsync<LibrarySearchHitDto[]>(search + "%25"))!.Single().LessonId, Is.EqualTo(id));
                const string fullSearch = "/api/library/catalog/matches?q=";
                Assert.That(await member.GetFromJsonAsync<Guid[]>(fullSearch + "IDEA"), Is.EqualTo(new[] { categoryId }));
                Assert.That(await admin.GetFromJsonAsync<Guid[]>(fullSearch + "IDEA"), Is.Empty);
                Assert.That(await member.GetFromJsonAsync<Guid[]>(fullSearch + "brush"), Is.EqualTo(new[] { categoryId }));
                Guid[] allMatches = new Guid[9];
                for (int index = 0; index < allMatches.Length; index++)
                {
                    using HttpResponseMessage extra = await SendAsync(admin, owner, HttpMethod.Post, "/api/library/categories",
                        new { title = $"Ink study {index + 1}", category = "etching", tags = new[] { "presswork" } });
                    allMatches[index] = await ResultIdAsync(extra);
                }
                Assert.That(await member.GetFromJsonAsync<LibrarySearchHitDto[]>(search + "etching"), Has.Length.EqualTo(8));
                Assert.That(await member.GetFromJsonAsync<Guid[]>(fullSearch + "etching"), Is.EquivalentTo(allMatches));
                Assert.That(await member.GetFromJsonAsync<Guid[]>(fullSearch + "presswork"), Is.EquivalentTo(allMatches));
                using HttpClient anonymous = factory.CreateBrowser();
                using HttpResponseMessage privateSearch = await anonymous.GetAsync(search + "idea");
                Assert.That(privateSearch.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
                using HttpResponseMessage denied = await SendAsync(admin, owner, HttpMethod.Delete, note + "?revision=" + first.Revision);
                Assert.That(denied.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
                using HttpResponseMessage edit = await SendAsync(member, viewer, HttpMethod.Put, note, new { text = "Second draft", first.AtMs, first.Revision });
                Assert.That(edit.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                using HttpResponseMessage stale = await SendAsync(member, viewer, HttpMethod.Delete, note + "?revision=" + first.Revision);
                Assert.That(stale.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));

                byte[] image = await File.ReadAllBytesAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "Media", "answer.avif"));
                Guid quiz = await AddTransferQuizAsync(admin, owner, $"/api/library/categories/{categoryId}", image);
                LessonDto quizEntry = (await member.GetFromJsonAsync<LessonDto>($"/api/library/lessons/{quiz}"))!;
                using HttpResponseMessage passed = await SendAsync(member, viewer, HttpMethod.Post,
                    $"/api/library/lessons/{quiz}/quiz/{quizEntry.QuizVersion}/grade", new[] { new[] { 0 } });
                passed.EnsureSuccessStatusCode();
                Assert.That(await member.GetFromJsonAsync<LessonProgressDto[]>("/api/library/progress"), Has.Length.EqualTo(2));

                using HttpResponseMessage retained = await SendAsync(admin, owner, HttpMethod.Put, url + "/playback",
                    new { initial.VideoKey, positionMs = 2000, durationMs = 10000, watched = new[] { 0, 2000 } });
                retained.EnsureSuccessStatusCode();
                using HttpResponseMessage bookmark = await SendAsync(member, viewer, HttpMethod.Put, $"/api/library/favorites/{categoryId}");
                bookmark.EnsureSuccessStatusCode();
                using HttpResponseMessage reset = await SendAsync(member, viewer, HttpMethod.Delete, "/api/library/progress");
                Assert.That(reset.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(await member.GetFromJsonAsync<LessonProgressDto[]>("/api/library/progress"), Is.Empty);
                Assert.That(await admin.GetFromJsonAsync<LessonProgressDto[]>("/api/library/progress"), Has.Length.EqualTo(1));
                Assert.That(await member.GetFromJsonAsync<Guid[]>("/api/library/favorites"), Is.EqualTo(new[] { categoryId }));
                PlaybackDto resetPlayback = (await member.GetFromJsonAsync<PlaybackDto>(url + "/playback"))!;
                Assert.That(resetPlayback.PositionMs, Is.Zero);
                Assert.That(resetPlayback.Watched, Is.Empty);
                Assert.That(resetPlayback.VideoKey, Is.Not.EqualTo(initial.VideoKey));
                using HttpResponseMessage stalePlayback = await Watch(10000, 0, 10000);
                Assert.That(stalePlayback.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
                using HttpResponseMessage freshPlayback = await SendAsync(member, viewer, HttpMethod.Put, url + "/playback",
                    new { resetPlayback.VideoKey, positionMs = 2000, durationMs = 10000, watched = new[] { 0, 2000 } });
                freshPlayback.EnsureSuccessStatusCode();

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
