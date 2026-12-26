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
        public async Task AdminSavesCourseWithAnAuthorAndManagesItsProtectedCover()
        {
            const string coursesUrl = "/api/library/categories";
            const string authorsUrl = "/api/library/authors";
            const string png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAACklEQVR4nGNgAAAAAgABSK+kcQAAAABJRU5ErkJggg==";
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-course-cover-");
            using TestOpenIdProvider provider = new();
            try
            {
                await using LectoryFactory factory = new(provider, media.FullName);
                using HttpClient admin = factory.CreateBrowser();
                await ConfigureOpenIdAsync(admin, allowRegistration: true);
                JsonElement auth = await SessionAsync(admin);

                using HttpResponseMessage invalid = await SendAsync(admin, auth, HttpMethod.Post, coursesUrl,
                    new { title = "Invalid cover", authorName = "Unused author", coverData = "PHN2Zy8+" });
                Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

                HttpResponseMessage[] created = await Task.WhenAll(
                    SendAsync(admin, auth, HttpMethod.Post, coursesUrl, new { title = "First", authorName = "  The School  ", coverData = png }),
                    SendAsync(admin, auth, HttpMethod.Post, coursesUrl, new { title = "Second", authorName = "THE SCHOOL" }));
                using HttpResponseMessage first = created[0];
                using HttpResponseMessage second = created[1];
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Guid id = (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                string courseUrl = $"{coursesUrl}/{id}";
                string coverUrl = $"{courseUrl}/cover";

                string[] authors = (await admin.GetFromJsonAsync<string[]>(authorsUrl))!;
                CourseDto[] courses = (await admin.GetFromJsonAsync<CourseDto[]>(coursesUrl))!;
                Assert.That(authors, Has.Length.EqualTo(1));
                Assert.That(courses, Has.Length.EqualTo(2));
                Assert.That(courses.Select(course => course.AuthorName), Is.All.EqualTo(authors[0]));
                string? firstVersion = courses.Single(course => course.Id == id).CoverVersion;
                Assert.That(firstVersion, Is.Not.Null);

                using HttpClient reader = factory.CreateBrowser();
                using HttpResponseMessage anonymous = await reader.GetAsync(coverUrl);
                Assert.That(anonymous.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
                await CompleteOpenIdAsync(reader, provider, "cover-reader", "cover-viewer");
                using HttpResponseMessage cover = await reader.GetAsync(coverUrl);
                Assert.That(cover.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(cover.Headers.CacheControl?.Public, Is.True);
                Assert.That(cover.Headers.CacheControl?.MaxAge, Is.EqualTo(TimeSpan.FromDays(365)));
                Assert.That(cover.Content.Headers.ContentType?.MediaType, Is.EqualTo("image/png"));
                Assert.That(await cover.Content.ReadAsByteArrayAsync(), Is.EqualTo(Convert.FromBase64String(png)));

                using HttpResponseMessage edit = await SendAsync(admin, auth, HttpMethod.Put, courseUrl,
                    new { title = "Updated", coverData = png });
                Assert.That(edit.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                CourseShelfDto? updated = await reader.GetFromJsonAsync<CourseShelfDto>(courseUrl);
                Assert.That(updated!.Course.AuthorName, Is.EqualTo(authors[0]));
                Assert.That(updated.Course.CoverVersion, Is.Not.EqualTo(firstVersion));
                Assert.That(media.EnumerateFiles("*.png", SearchOption.AllDirectories).Count(), Is.EqualTo(1));

                using HttpResponseMessage remove = await SendAsync(admin, auth, HttpMethod.Put, courseUrl,
                    new { title = "Updated", authorName = "", removeCover = true });
                Assert.That(remove.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                using HttpResponseMessage removed = await reader.GetAsync(coverUrl);
                Assert.That(removed.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
                Assert.That(media.EnumerateFiles("*.png", SearchOption.AllDirectories), Is.Empty);
                updated = await reader.GetFromJsonAsync<CourseShelfDto>(courseUrl);
                Assert.That(updated!.Course.AuthorName, Is.Null);
            }
            finally
            {
                media.Delete(recursive: true);
            }
        }
    }
}
