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
        public async Task ContentWarningConfirmationIsPersonalAndStoredOncePerCourse()
        {
            const string courses = "/api/library/categories";
            const string lessons = "/api/library/lessons";
            const string preferences = "/api/auth/preferences/";
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-content-warning-");
            try
            {
                await File.WriteAllTextAsync(Path.Join(media.FullName, "lesson.mp4"), "video");
                using TestOpenIdProvider provider = new();
                await using LectoryFactory factory = new(provider, media.FullName);
                using HttpClient admin = factory.CreateBrowser();
                await ConfigureOpenIdAsync(admin, allowRegistration: true);
                JsonElement owner = await SessionAsync(admin);
                using HttpResponseMessage created = await SendAsync(admin, owner, HttpMethod.Post, courses,
                    new { title = "Professional practice" });
                Guid course = await ResultIdAsync(created);
                string key = $"sensitive-course-{course}";

                using HttpClient member = factory.CreateBrowser();
                await CompleteOpenIdAsync(member, provider, "content-warning-reader", "reader");
                JsonElement viewer = await SessionAsync(member);
                JsonElement previous = viewer.GetProperty("user").GetProperty("preferences");
                using HttpResponseMessage ordinary = await SendAsync(member, viewer, HttpMethod.Put, preferences + key, new { value = "true" });
                Assert.That(ordinary.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                using HttpResponseMessage lessonCreated = await SendAsync(admin, owner, HttpMethod.Post, lessons,
                    new { categoryId = course, title = "Case study", videoPath = "lesson.mp4", hasSensitiveContent = true });
                Guid lesson = await ResultIdAsync(lessonCreated);
                LessonDto detail = (await member.GetFromJsonAsync<LessonDto>($"{lessons}/{lesson}"))!;
                Assert.That(detail.HasSensitiveContent, Is.True);
                Assert.That(detail.CourseHasSensitiveContent, Is.False);

                using HttpResponseMessage invalid = await SendAsync(member, viewer, HttpMethod.Put, preferences + key, new { value = "false" });
                Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                using HttpResponseMessage saved = await SendAsync(member, viewer, HttpMethod.Put, preferences + key, new { value = "true" });
                Assert.That(saved.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                using HttpResponseMessage repeated = await SendAsync(member, viewer, HttpMethod.Put, preferences + key, new { value = "true" });
                Assert.That(repeated.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                JsonElement values = (await SessionAsync(member)).GetProperty("user").GetProperty("preferences");
                Assert.That(values.EnumerateObject().Count(), Is.EqualTo(previous.EnumerateObject().Count() + 1));
                Assert.That(values.GetProperty(key).GetString(), Is.EqualTo("true"));
                Assert.That((await SessionAsync(admin)).GetProperty("user").GetProperty("preferences").TryGetProperty(key, out _), Is.False);

                using HttpResponseMessage courseUpdated = await SendAsync(admin, owner, HttpMethod.Put, $"{courses}/{course}",
                    new { title = "Professional practice", hasSensitiveContent = true });
                courseUpdated.EnsureSuccessStatusCode();
                CourseShelfDto shelf = (await member.GetFromJsonAsync<CourseShelfDto>($"{courses}/{course}"))!;
                Assert.That(shelf.Course.HasSensitiveContent, Is.True);
                Assert.That(shelf.Lessons.Single().CourseHasSensitiveContent, Is.True);

                using HttpResponseMessage ownerConfirmed = await SendAsync(admin, owner, HttpMethod.Put, preferences + key, new { value = "true" });
                ownerConfirmed.EnsureSuccessStatusCode();
                using HttpResponseMessage reset = await SendAsync(member, viewer, HttpMethod.Delete, preferences + "sensitive-courses");
                Assert.That(reset.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                JsonElement cleared = (await SessionAsync(member)).GetProperty("user").GetProperty("preferences");
                Assert.That(cleared.TryGetProperty(key, out _), Is.False);
                Assert.That(cleared.EnumerateObject().Select(entry => entry.Name), Is.EquivalentTo(previous.EnumerateObject().Select(entry => entry.Name)));
                Assert.That((await SessionAsync(admin)).GetProperty("user").GetProperty("preferences").GetProperty(key).GetString(), Is.EqualTo("true"));
            }
            finally
            {
                media.Delete(recursive: true);
            }
        }
    }
}
