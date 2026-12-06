// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Dto;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        [Test]
        public async Task LessonAttachmentsArePrivateAndRetriesDoNotDuplicateFiles()
        {
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-attachments-");
            using TestOpenIdProvider provider = new();
            try
            {
                await File.WriteAllBytesAsync(Path.Join(media.FullName, "lesson.mp4"), [1]);
                await using LectoryFactory factory = new(provider, media.FullName);
                using HttpClient admin = factory.CreateBrowser();
                await ConfigureOpenIdAsync(admin, allowRegistration: true);
                JsonElement session = await SessionAsync(admin);
                using HttpResponseMessage course = await SendAsync(admin, session, HttpMethod.Post,
                    "/api/library/categories", new { title = "Materials" });
                Guid categoryId = (await course.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                using HttpResponseMessage lesson = await SendAsync(admin, session, HttpMethod.Post,
                    "/api/library/lessons", new { categoryId, title = "Introduction", videoPath = "lesson.mp4" });
                Guid lessonId = (await lesson.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                string lessonUrl = $"/api/library/lessons/{lessonId}";
                string listUrl = lessonUrl + "/attachments";
                Guid id = Guid.NewGuid();
                string fileUrl = $"{listUrl}/{id}";
                const string name = "Презентация.pdf";
                byte[] content = [37, 80, 68, 70, 45];

                using HttpClient anonymous = factory.CreateBrowser();
                using HttpResponseMessage privateList = await anonymous.GetAsync(listUrl);
                Assert.That(privateList.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
                using HttpClient member = factory.CreateBrowser();
                await CompleteOpenIdAsync(member, provider, "materials-reader", "reader");
                JsonElement memberSession = await SessionAsync(member);
                using HttpResponseMessage forbidden = await UploadMaterialAsync(member, memberSession, fileUrl, name, content);
                Assert.That(forbidden.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                using HttpResponseMessage invalid = await UploadMaterialAsync(admin, session, fileUrl, name, []);
                Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

                HttpResponseMessage[] responses = await Task.WhenAll(
                    UploadMaterialAsync(admin, session, fileUrl, name, content),
                    UploadMaterialAsync(admin, session, fileUrl, name, content));
                using HttpResponseMessage first = responses[0];
                using HttpResponseMessage retry = responses[1];
                Assert.That(responses.Select(response => response.StatusCode), Is.All.EqualTo(HttpStatusCode.NoContent));

                LessonAttachmentDto[]? list = await member.GetFromJsonAsync<LessonAttachmentDto[]>(listUrl);
                LessonAttachmentDto saved = list!.Single();
                Assert.That(saved.Id, Is.EqualTo(id));
                Assert.That(saved.Name, Is.EqualTo(name));
                Assert.That(saved.SizeBytes, Is.EqualTo(content.Length));
                await VerifyAttachmentMetadataAsync(member, categoryId, lessonId, 1);
                string folder = Path.Join(media.FullName, "attachments");
                Assert.That(Directory.GetFiles(folder, "*.bin", SearchOption.AllDirectories), Has.Length.EqualTo(1));

                using HttpResponseMessage renamed = await UploadMaterialAsync(admin, session, fileUrl, "Other.pdf", content);
                Assert.That(renamed.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
                using HttpResponseMessage privateFile = await anonymous.GetAsync(fileUrl);
                Assert.That(privateFile.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
                using HttpResponseMessage downloaded = await member.GetAsync(fileUrl);
                Assert.That(downloaded.Content.Headers.ContentDisposition?.DispositionType, Is.EqualTo("attachment"));
                Assert.That(downloaded.Content.Headers.ContentDisposition?.FileNameStar, Is.EqualTo(name));
                Assert.That(await downloaded.Content.ReadAsByteArrayAsync(), Is.EqualTo(content));
                string previewUrl = fileUrl + "/preview";
                using HttpResponseMessage privatePreview = await anonymous.GetAsync(previewUrl);
                Assert.That(privatePreview.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

                using HttpRequestMessage rangeRequest = new(HttpMethod.Get, previewUrl);
                rangeRequest.Headers.Range = new RangeHeaderValue(0, 2);
                using HttpResponseMessage preview = await member.SendAsync(rangeRequest);
                Assert.That(preview.StatusCode, Is.EqualTo(HttpStatusCode.PartialContent));
                Assert.That(preview.Content.Headers.ContentDisposition?.DispositionType, Is.EqualTo("inline"));
                Assert.That(preview.Content.Headers.ContentDisposition?.FileNameStar, Is.EqualTo(name));
                Assert.That(preview.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/pdf"));
                Assert.That(preview.Headers.GetValues("X-Content-Type-Options"), Is.EqualTo(new[] { "nosniff" }));
                Assert.That(await preview.Content.ReadAsByteArrayAsync(), Is.EqualTo(content[..3]));
                using HttpResponseMessage noDelete = await SendAsync(member, memberSession, HttpMethod.Delete, fileUrl);
                Assert.That(noDelete.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

                using HttpResponseMessage deleted = await SendAsync(admin, session, HttpMethod.Delete, fileUrl);
                Assert.That(deleted.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                using HttpResponseMessage removed = await member.GetAsync(fileUrl);
                Assert.That(removed.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
                await VerifyAttachmentMetadataAsync(member, categoryId, lessonId, 0);
                Assert.That(Directory.GetFiles(folder, "*.bin", SearchOption.AllDirectories), Is.Empty);

                using HttpResponseMessage second = await UploadMaterialAsync(admin, session, fileUrl, name, content);
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                string invalidPdfUrl = $"{listUrl}/{Guid.NewGuid()}";
                using HttpResponseMessage invalidPdf = await UploadMaterialAsync(admin, session, invalidPdfUrl, "Notes.pdf", [1, 2, 3]);
                Assert.That(invalidPdf.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                using HttpResponseMessage invalidPreview = await member.GetAsync(invalidPdfUrl + "/preview");
                Assert.That(invalidPreview.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

                string markdownUrl = $"{listUrl}/{Guid.NewGuid()}";
                byte[] markdown = "# Summary"u8.ToArray();
                using HttpResponseMessage uploadedMarkdown = await UploadMaterialAsync(admin, session, markdownUrl, "Summary.md", markdown);
                Assert.That(uploadedMarkdown.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                using HttpResponseMessage readMarkdown = await member.GetAsync(markdownUrl);
                Assert.That(await readMarkdown.Content.ReadAsByteArrayAsync(), Is.EqualTo(markdown));
                using HttpResponseMessage unavailablePreview = await member.GetAsync(markdownUrl + "/preview");
                Assert.That(unavailablePreview.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(unavailablePreview.Content.Headers.ContentType?.MediaType, Is.EqualTo("text/plain"));

                foreach ((string fileName, string? mimeType, bool sandbox) in new (string, string?, bool)[]
                {
                    ("Illustration.PNG", "image/png", false),
                    ("Cover.avif", "image/avif", false),
                    ("Notes.txt", "text/plain", false),
                    ("Results.csv", "text/plain", false),
                    ("Example.js", "text/plain", false),
                    ("Example.html", "text/html", true),
                    ("Drawing.svg", "image/svg+xml", true),
                    ("Recording.mp3", "audio/mpeg", false),
                    ("Lesson.webm", "video/webm", false),
                    ("Materials.zip", null, false),
                })
                {
                    Guid attachmentId = Guid.NewGuid();
                    string url = $"{listUrl}/{attachmentId}";
                    using HttpResponseMessage upload = await UploadMaterialAsync(admin, session, url, fileName, markdown);
                    Assert.That(upload.StatusCode, Is.EqualTo(HttpStatusCode.NoContent), fileName);

                    JsonElement attachments = await member.GetFromJsonAsync<JsonElement>(listUrl);
                    bool canPreview = attachments.EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == attachmentId)
                        .GetProperty("canPreview").GetBoolean();
                    Assert.That(canPreview, Is.EqualTo(mimeType is not null), fileName);

                    using HttpResponseMessage inline = await member.GetAsync(url + "/preview");
                    if (mimeType is null)
                    {
                        Assert.That(inline.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), fileName);
                        using HttpResponseMessage archive = await member.GetAsync(url);
                        Assert.That(archive.Content.Headers.ContentDisposition?.DispositionType, Is.EqualTo("attachment"), fileName);
                        continue;
                    }

                    Assert.That(inline.StatusCode, Is.EqualTo(HttpStatusCode.OK), fileName);
                    Assert.That(inline.Content.Headers.ContentType?.MediaType, Is.EqualTo(mimeType), fileName);
                    Assert.That(inline.Content.Headers.ContentDisposition?.DispositionType, Is.EqualTo("inline"), fileName);
                    Assert.That(await inline.Content.ReadAsByteArrayAsync(), Is.EqualTo(markdown), fileName);
                    if (sandbox)
                    {
                        Assert.That(inline.Headers.GetValues("Content-Security-Policy").Single(), Does.StartWith("sandbox;"), fileName);
                        Assert.That(inline.Headers.GetValues("Referrer-Policy").Single(), Is.EqualTo("no-referrer"), fileName);
                    }
                }

                using HttpResponseMessage removedLesson = await SendAsync(admin, session, HttpMethod.Delete, lessonUrl);
                Assert.That(removedLesson.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(Directory.GetFiles(folder, "*.bin", SearchOption.AllDirectories), Is.Empty);
            }
            finally
            {
                media.Delete(recursive: true);
            }
        }

        private static async Task VerifyAttachmentMetadataAsync(HttpClient browser, Guid courseId, Guid lessonId, int count)
        {
            CourseDto[] cards = (await browser.GetFromJsonAsync<CourseDto[]>($"/api/library/catalog/cards?ids={courseId}"))!;
            Assert.That(cards.Single().HasAttachments, Is.EqualTo(count > 0));
            CourseShelfDto shelf = (await browser.GetFromJsonAsync<CourseShelfDto>($"/api/library/categories/{courseId}"))!;
            Assert.That(shelf.Lessons.Single(item => item.Id == lessonId).AttachmentCount, Is.EqualTo(count));
            LessonDto lesson = (await browser.GetFromJsonAsync<LessonDto>($"/api/library/lessons/{lessonId}"))!;
            Assert.That(lesson.AttachmentCount, Is.EqualTo(count));
        }

        private static async Task<HttpResponseMessage> UploadMaterialAsync(
            HttpClient browser, JsonElement session, string url, string name, byte[] bytes)
        {
            using HttpRequestMessage request = new(HttpMethod.Put, url);
            request.Headers.Add("X-CSRF-Token", session.GetProperty("requestToken").GetString());
            MultipartFormDataContent form = new();
            form.Add(new ByteArrayContent(bytes), "file", name);
            request.Content = form;
            return await browser.SendAsync(request);
        }
    }
}
