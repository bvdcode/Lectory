// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Dto;
using NUnit.Framework;
using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        [Test]
        public async Task CourseUploadResumesAfterRetryAndPublishesOnePlayableLesson()
        {
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-upload-");
            using TestOpenIdProvider provider = new();
            try
            {
                await using LectoryFactory factory = new(provider, media.FullName);
                using HttpClient admin = factory.CreateBrowser();
                await ConfigureOpenIdAsync(admin, allowRegistration: true);
                JsonElement session = await SessionAsync(admin);
                using HttpResponseMessage course = await SendAsync(admin, session, HttpMethod.Post, "/api/library/categories", new { title = "Drawing" });
                Guid courseId = (await course.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                Guid id = Guid.NewGuid();
                string courseUrl = $"/api/library/categories/{courseId}";
                byte[] video = await File.ReadAllBytesAsync(Path.Combine(TestContext.CurrentContext.TestDirectory,"Media","lesson.mp4"));
                string url = $"{courseUrl}/uploads/{id}/{video.Length}/mp4";
                using HttpClient member = factory.CreateBrowser();
                await CompleteOpenIdAsync(member, provider, "upload-reader", "reader");
                using HttpResponseMessage denied = await member.GetAsync(url);
                Assert.That(denied.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                using HttpResponseMessage uppercase = await admin.GetAsync($"{courseUrl}/uploads/{id}/{video.Length}/MP4");
                Assert.That(uppercase.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                using HttpResponseMessage first = await UploadBytesAsync(admin, session, url, 0, video[..3]);
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                JsonElement saved = await admin.GetFromJsonAsync<JsonElement>(url);
                Assert.That(saved.GetProperty("offset").GetInt64(), Is.EqualTo(3));
                using HttpResponseMessage duplicate = await UploadBytesAsync(admin, session, url, 0, video[..3]);
                Assert.That(duplicate.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
                string description = "## Ink notes\n\n" + new string('x', 3300);
                object details = new { title = "  Ink  ", description };
                using HttpResponseMessage early = await SendAsync(admin, session, HttpMethod.Post, url, details);
                Assert.That(early.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
                CourseShelfDto? partial = await member.GetFromJsonAsync<CourseShelfDto>(courseUrl);
                Assert.That(partial!.Lessons, Is.Empty);
                using HttpResponseMessage tail = await UploadBytesAsync(admin, session, url, 3, video[3..]);
                Assert.That(tail.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                using HttpResponseMessage publish = await SendAsync(admin, session, HttpMethod.Post, url, details);
                Assert.That(publish.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                using HttpResponseMessage preview = await member.GetAsync($"/api/library/lessons/{id}/preview");
                Assert.That(preview.Content.Headers.ContentType?.MediaType, Is.EqualTo("image/png"));
                using HttpResponseMessage poster = await member.GetAsync($"/api/library/lessons/{id}/preview?poster=true");
                Assert.That(poster.Content.Headers.ContentType?.MediaType, Is.EqualTo("image/png"));
                byte[] frame = await poster.Content.ReadAsByteArrayAsync();
                Assert.That(BinaryPrimitives.ReadInt32BigEndian(frame.AsSpan(16, 4)), Is.EqualTo(48));
                Assert.That(BinaryPrimitives.ReadInt32BigEndian(frame.AsSpan(20, 4)), Is.EqualTo(32));
                Assert.That(Directory.GetFiles(Path.Combine(media.FullName, "previews"), "*.png"), Has.Length.EqualTo(2));
                await VerifyLessonCoverAsync(admin, member, session, courseUrl, id, frame);
                string timelineUrl = $"/api/library/lessons/{id}/timeline.vtt";
                string timeline = await member.GetStringAsync(timelineUrl);
                Assert.That(timeline, Does.Contain("00:00:00.000 --> 00:00:03.000"));
                string[] entries = timeline.Split('\n').Where(line => line.StartsWith("timeline/", StringComparison.Ordinal)).ToArray();
                Assert.That(entries, Has.Length.EqualTo(2));
                Uri firstFrame = new(new Uri(member.BaseAddress!, timelineUrl), entries[0]);
                using HttpResponseMessage frameResponse = await member.GetAsync(firstFrame);
                Assert.That(frameResponse.Content.Headers.ContentType?.MediaType, Is.EqualTo("image/png"));
                byte[] thumbnail = await frameResponse.Content.ReadAsByteArrayAsync();
                Assert.That(BinaryPrimitives.ReadInt32BigEndian(thumbnail.AsSpan(16, 4)), Is.EqualTo(160));
                Assert.That(BinaryPrimitives.ReadInt32BigEndian(thumbnail.AsSpan(20, 4)), Is.EqualTo(90));
                using HttpResponseMessage staleFrame = await member.GetAsync(firstFrame.AbsolutePath + "?revision=stale");
                Assert.That(staleFrame.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
                Assert.That(Directory.GetFiles(Path.Combine(media.FullName, "previews"), "*.png", SearchOption.AllDirectories),
                    Has.Length.EqualTo(3));
                string infoUrl = $"/api/library/lessons/{id}/video-info";
                using HttpClient anonymous = factory.CreateBrowser();
                using HttpResponseMessage privateInfo = await anonymous.GetAsync(infoUrl);
                Assert.That(privateInfo.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
                using HttpResponseMessage privateFrame = await anonymous.GetAsync(firstFrame);
                Assert.That(privateFrame.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
                LessonVideoInfoDto? info = await member.GetFromJsonAsync<LessonVideoInfoDto>(infoUrl);
                Assert.That(info, Is.Not.Null);
                Assert.Multiple(() =>
                {
                    Assert.That(info!.SizeBytes, Is.EqualTo(video.Length));
                    Assert.That(info.Container, Is.EqualTo("mp4"));
                    Assert.That(info.VideoCodec, Is.EqualTo("h264"));
                    Assert.That(info.AudioCodecs, Is.Empty);
                    Assert.That(info.Width, Is.EqualTo(48));
                    Assert.That(info.Height, Is.EqualTo(32));
                    Assert.That(info.DurationSeconds, Is.EqualTo(4).Within(0.01));
                    Assert.That(info.FrameRate, Is.EqualTo(2).Within(0.01));
                    Assert.That(info.MatchesRecommendedFormat, Is.True);
                });
                string invalidUrl = $"{courseUrl}/uploads/{Guid.NewGuid()}/3/mp4";
                using HttpResponseMessage invalidAppend = await UploadBytesAsync(admin,session,invalidUrl,0,[1,2,3]);
                using HttpResponseMessage invalidPublish = await SendAsync(admin,session,HttpMethod.Post,invalidUrl,details);
                Assert.That(invalidPublish.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
                JsonElement invalidReason = await invalidPublish.Content.ReadFromJsonAsync<JsonElement>();
                Assert.That(invalidReason.GetProperty("reason").GetString(), Is.EqualTo("UnreadableContainer"));
                string mismatchedUrl = $"{courseUrl}/uploads/{Guid.NewGuid()}/{video.Length}/webm";
                using HttpResponseMessage mismatchedAppend = await UploadBytesAsync(admin, session, mismatchedUrl, 0, video);
                Assert.That(mismatchedAppend.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                using HttpResponseMessage mismatchedPublish = await SendAsync(admin, session, HttpMethod.Post, mismatchedUrl, details);
                Assert.That(mismatchedPublish.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
                JsonElement mismatchedReason = await mismatchedPublish.Content.ReadFromJsonAsync<JsonElement>();
                Assert.That(mismatchedReason.GetProperty("reason").GetString(), Is.EqualTo("ContainerMismatch"));
                using HttpResponseMessage replay = await SendAsync(admin, session, HttpMethod.Post, url, details);
                Assert.That(replay.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                CourseShelfDto? shelf = await member.GetFromJsonAsync<CourseShelfDto>(courseUrl);
                Assert.That(shelf!.Lessons.Single().Title, Is.EqualTo("Ink"));
                Assert.That(shelf.Lessons.Single().Description, Is.EqualTo(description));
                string videoUrl = $"/api/library/lessons/{id}/video";
                using HttpRequestMessage navigation = new(HttpMethod.Get, videoUrl);
                navigation.Headers.Add("Sec-Fetch-Mode", "navigate");
                using HttpResponseMessage forbiddenNavigation = await member.SendAsync(navigation);
                Assert.That(forbiddenNavigation.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                using HttpRequestMessage request = new(HttpMethod.Get, videoUrl);
                request.Headers.Add("Sec-Fetch-Mode", "no-cors");
                request.Headers.Range = new RangeHeaderValue(2, 4);
                using HttpResponseMessage range = await member.SendAsync(request);
                Assert.That(range.StatusCode, Is.EqualTo(HttpStatusCode.PartialContent));
                Assert.That(await range.Content.ReadAsByteArrayAsync(), Is.EqualTo(video[2..5]));
                LessonDto adminLesson = (await admin.GetFromJsonAsync<LessonDto>($"/api/library/lessons/{id}"))!;
                CourseShelfDto adminShelf = (await admin.GetFromJsonAsync<CourseShelfDto>(courseUrl))!;
                Assert.That(adminShelf.Lessons.Single().VideoPath, Is.Null);
                string storedVideo = Path.Combine(media.FullName, adminLesson.VideoPath!);
                File.Move(storedVideo, storedVideo + ".bak");
                try
                {
                    using HttpRequestMessage diagnostic = new(HttpMethod.Get, videoUrl);
                    diagnostic.Headers.Range = new RangeHeaderValue(0, 0);
                    using HttpResponseMessage missingFile = await member.SendAsync(diagnostic);
                    Assert.That(missingFile.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
                    JsonElement problem = await missingFile.Content.ReadFromJsonAsync<JsonElement>();
                    Assert.That(problem.GetProperty("reason").GetString(), Is.EqualTo("MediaFileUnavailable"));
                    Assert.That(missingFile.Headers.GetValues("X-Lectory-Media-Error").Single(), Is.EqualTo("MediaFileUnavailable"));
                    using HttpResponseMessage privateVideo = await anonymous.GetAsync(videoUrl);
                    Assert.That(privateVideo.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
                    Assert.That(privateVideo.Headers.Contains("X-Lectory-Media-Error"), Is.False);
                }
                finally
                {
                    File.Move(storedVideo + ".bak", storedVideo);
                }
                using HttpResponseMessage removed = await SendAsync(admin, session, HttpMethod.Delete, $"/api/library/lessons/{id}");
                Assert.That(removed.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                using HttpResponseMessage missingLesson = await member.GetAsync(videoUrl);
                Assert.That(missingLesson.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
                Assert.That(missingLesson.Headers.GetValues("X-Lectory-Media-Error").Single(), Is.EqualTo("LessonMissing"));
                Assert.That(Directory.GetFiles(Path.Combine(media.FullName, "previews"), "*.png", SearchOption.AllDirectories),
                    Is.Empty);
                Assert.That(Directory.Exists(Path.Combine(media.FullName, "previews", id.ToString("N"))), Is.False);
            }
            finally
            {
                media.Delete(recursive: true);
            }
        }

        private static async Task VerifyLessonCoverAsync(HttpClient admin, HttpClient member, JsonElement session,
            string courseUrl, Guid id, byte[] frame)
        {
            string lesson = $"/api/library/lessons/{id}";
            string cover = lesson + "/cover";
            string poster = lesson + "/preview?poster=true";
            byte[] image = await File.ReadAllBytesAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "Media", "answer.avif"));
            using HttpResponseMessage denied = await UploadMaterialAsync(member, await SessionAsync(member), cover, "cover.avif", image);
            Assert.That(denied.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            using HttpResponseMessage uploaded = await UploadMaterialAsync(admin, session, cover, "cover.avif", image);
            Assert.That(uploaded.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            using HttpResponseMessage custom = await member.GetAsync(poster);
            Assert.That(custom.Content.Headers.ContentType?.MediaType, Is.EqualTo("image/avif"));
            Assert.That(await custom.Content.ReadAsByteArrayAsync(), Is.EqualTo(image));
            Assert.That(await member.GetByteArrayAsync(lesson + "/preview"), Is.EqualTo(image));
            LessonDto original = (await member.GetFromJsonAsync<LessonDto>(lesson))!;
            Assert.That(original.CoverVersion, Is.Not.Null);
            Assert.That((await member.GetFromJsonAsync<CourseShelfDto>(courseUrl))!.Lessons.Single().CoverVersion,
                Is.EqualTo(original.CoverVersion));

            using HttpResponseMessage invalid = await UploadMaterialAsync(admin, session, cover, "cover.png", [1, 2, 3]);
            Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(await member.GetByteArrayAsync(poster), Is.EqualTo(image));
            using HttpResponseMessage replaced = await UploadMaterialAsync(admin, session, cover, "cover.png", frame);
            replaced.EnsureSuccessStatusCode();
            Assert.That(await member.GetByteArrayAsync(poster), Is.EqualTo(frame));
            Assert.That((await member.GetFromJsonAsync<LessonDto>(lesson))!.CoverVersion, Is.Not.EqualTo(original.CoverVersion));
            using HttpResponseMessage reset = await SendAsync(admin, session, HttpMethod.Delete, cover);
            reset.EnsureSuccessStatusCode();
            Assert.That((await member.GetFromJsonAsync<LessonDto>(lesson))!.CoverVersion, Is.Null);
            Assert.That(await member.GetByteArrayAsync(poster), Is.EqualTo(frame));
            using HttpResponseMessage restored = await UploadMaterialAsync(admin, session, cover, "cover.avif", image);
            restored.EnsureSuccessStatusCode();
        }

        private static async Task<HttpResponseMessage> UploadBytesAsync(HttpClient client, JsonElement session, string url, long offset, byte[] bytes)
        {
            using HttpRequestMessage request = new(HttpMethod.Put, $"{url}?offset={offset}");
            request.Content = new ByteArrayContent(bytes);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            request.Headers.Add("X-CSRF-Token", session.GetProperty("requestToken").GetString());
            return await client.SendAsync(request);
        }
    }
}
