// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Dto;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        [Test]
        public async Task AdminOrganizesLessonsAndMembersStreamProtectedVideosWithByteRanges()
        {
            using TestOpenIdProvider provider = new();
            DirectoryInfo temporary = Directory.CreateTempSubdirectory("lectory-library-");
            try
            {
                DirectoryInfo media = temporary.CreateSubdirectory("media");
                DirectoryInfo folder = media.CreateSubdirectory("lessons");
                byte[] video = [1, 2, 3, 4, 5];
                string videoPath = Path.Combine(folder.FullName, "first.mp4");
                await File.WriteAllBytesAsync(videoPath, video);
                string outside = Path.Combine(temporary.FullName, "outside.mp4");
                await File.WriteAllBytesAsync(outside, [9]);
                if (!OperatingSystem.IsWindows())
                {
                    File.CreateSymbolicLink(Path.Combine(media.FullName, "linked.mp4"), outside);
                }

                await using LectoryFactory factory = new(provider, media.FullName);
                using HttpClient admin = factory.CreateBrowser();
                await ConfigureOpenIdAsync(admin, allowRegistration: true);
                JsonElement auth = await SessionAsync(admin);
                string[]? files = await admin.GetFromJsonAsync<string[]>("/api/library/files");
                Assert.That(files, Is.EqualTo(new[] { "lessons/first.mp4" }));

                using HttpResponseMessage create = await SendAsync(admin, auth, HttpMethod.Post,
                    "/api/library/categories", new { title = "  Photography  " });
                Assert.That(create.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Guid categoryId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                string categoryUrl = $"/api/library/categories/{categoryId}";

                using HttpResponseMessage unsafePath = await SendAsync(admin, auth, HttpMethod.Post, "/api/library/lessons",
                    new { categoryId, title = "Outside", videoPath = "../outside.mp4" });
                Assert.That(unsafePath.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                if (!OperatingSystem.IsWindows())
                {
                    using HttpResponseMessage linked = await SendAsync(admin, auth, HttpMethod.Post, "/api/library/lessons",
                        new { categoryId, title = "Linked", videoPath = "linked.mp4" });
                    Assert.That(linked.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                }

                using HttpResponseMessage lesson = await SendAsync(admin, auth, HttpMethod.Post, "/api/library/lessons",
                    new { categoryId, title = "First lesson", videoPath = "lessons/first.mp4" });
                Assert.That(lesson.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Guid lessonId = (await lesson.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                string lessonUrl = $"/api/library/lessons/{lessonId}";
                string description = "## Camera settings\n\n" + new string('x', 4200);
                using HttpResponseMessage edit = await SendAsync(admin, auth, HttpMethod.Put, lessonUrl,
                    new { categoryId, title = "First lesson", videoPath = "lessons/first.mp4", description });
                Assert.That(edit.StatusCode, Is.EqualTo(HttpStatusCode.OK));

                using HttpClient member = factory.CreateBrowser();
                using HttpResponseMessage anonymous = await member.GetAsync(lessonUrl + "/video");
                Assert.That(anonymous.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
                await CompleteOpenIdAsync(member, provider, "library-reader", "reader");
                CourseShelfDto? shelf = await member.GetFromJsonAsync<CourseShelfDto>(categoryUrl);
                Assert.That(shelf!.Course.Title, Is.EqualTo("Photography"));
                Assert.That(shelf.Lessons.Single().Id, Is.EqualTo(lessonId));
                LessonDto? visible = await member.GetFromJsonAsync<LessonDto>(lessonUrl);
                Assert.That(visible!.VideoPath, Is.Null);
                Assert.That(visible.Description, Is.EqualTo(description));

                using HttpRequestMessage request = new(HttpMethod.Get, lessonUrl + "/video");
                request.Headers.Range = new RangeHeaderValue(1, 3);
                using HttpResponseMessage range = await member.SendAsync(request);
                Assert.That(range.StatusCode, Is.EqualTo(HttpStatusCode.PartialContent));
                Assert.That(range.Content.Headers.ContentType?.MediaType, Is.EqualTo("video/mp4"));
                Assert.That(range.Content.Headers.ContentRange?.ToString(), Is.EqualTo("bytes 1-3/5"));
                byte[] segment = await range.Content.ReadAsByteArrayAsync();
                Assert.That(segment, Is.EqualTo(video[1..4]));

                using HttpResponseMessage occupied = await SendAsync(admin, auth, HttpMethod.Delete, categoryUrl);
                Assert.That(occupied.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
                using HttpResponseMessage deleted = await SendAsync(admin, auth, HttpMethod.Delete, lessonUrl);
                Assert.That(deleted.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                using HttpResponseMessage removedCategory = await SendAsync(admin, auth, HttpMethod.Delete, categoryUrl);
                Assert.That(removedCategory.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(File.Exists(videoPath), Is.True);
            }
            finally
            {
                temporary.Delete(recursive: true);
            }
        }
    }
}
