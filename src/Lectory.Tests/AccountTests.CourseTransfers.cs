// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Dto;
using Lectory.Server.Models.Transfers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Lectory.Server;
using NUnit.Framework;
using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        [Test]
        public async Task CourseTransferCopiesMaterialBetweenInstancesAndResumesVideo()
        {
            DirectoryInfo root = Directory.CreateTempSubdirectory("lectory-transfer-");
            try
            {
                using TestOpenIdProvider provider = new();
                DirectoryInfo sourceMedia = root.CreateSubdirectory("source");
                byte[] video = await File.ReadAllBytesAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "Media", "lesson.mp4"));
                byte[] audio = await File.ReadAllBytesAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "Media", "audio.m4a"));
                byte[] image = await File.ReadAllBytesAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "Media", "answer.avif"));
                await File.WriteAllBytesAsync(Path.Join(sourceMedia.FullName, "lesson.mp4"), video);
                await File.WriteAllBytesAsync(Path.Join(sourceMedia.FullName, "audio.m4a"), audio);
                await using LectoryFactory source = new(provider, sourceMedia.FullName);
                using HttpClient admin = source.CreateBrowser();
                await ConfigureOpenIdAsync(admin, allowRegistration: true);
                JsonElement session = await SessionAsync(admin);
                const string library = "/api/library/categories";
                using HttpResponseMessage created = await SendAsync(admin, session, HttpMethod.Post, library,
                    new { title = "Drawing", authorName = "School", category = " Art ", tags = new[] { " Charcoal ", "CHARCOAL" }, description = "Course details", coverData = Convert.ToBase64String(image), hasSensitiveContent = true });
                Guid categoryId = await ResultIdAsync(created);
                CatalogEntryDto[] index = (await admin.GetFromJsonAsync<CatalogEntryDto[]>("/api/library/catalog"))!;
                Assert.That(index.Single().Category, Is.EqualTo("Art"));
                Assert.That(index.Single().Tags, Is.EqualTo(new[] { "Charcoal" }));
                Assert.That((await admin.GetFromJsonAsync<CourseDto[]>($"/api/library/catalog/cards?ids={categoryId}"))!.Single().Id, Is.EqualTo(categoryId));
                Assert.That((await admin.GetFromJsonAsync<LibrarySearchHitDto[]>("/api/library/search?q=harco"))!.Single().CourseId, Is.EqualTo(categoryId));
                string sourceCourse = $"{library}/{categoryId}";
                string description = "## Full transcript\n" + new string('x', 3100);
                using HttpResponseMessage videoLesson = await SendAsync(admin, session, HttpMethod.Post, "/api/library/lessons",
                    new { categoryId, title = "01. Video", description, videoPath = "lesson.mp4", hasSensitiveContent = true });
                Guid lesson = await ResultIdAsync(videoLesson);
                string sourceLesson = $"/api/library/lessons/{lesson}";
                using HttpResponseMessage lessonCover = await UploadMaterialAsync(admin, session, sourceLesson + "/cover", "lesson.avif", image);
                lessonCover.EnsureSuccessStatusCode();
                Guid quiz = await AddTransferQuizAsync(admin, session, sourceCourse, image);
                using HttpResponseMessage reading = await SendAsync(admin, session, HttpMethod.Post, "/api/library/lessons",
                    new { categoryId, title = "03. Reading", description = "# Assignment" });
                Guid textId = await ResultIdAsync(reading);
                using HttpResponseMessage listening = await SendAsync(admin, session, HttpMethod.Post, "/api/library/lessons",
                    new { categoryId, title = "04. Listening", videoPath = "audio.m4a" });
                Guid audioId = await ResultIdAsync(listening);
                using HttpResponseMessage block = await SendAsync(admin, session, HttpMethod.Post, sourceCourse + "/blocks",
                    new { title = "Introduction", position = 3, lessonIds = new[] { lesson, quiz, textId, audioId } });
                block.EnsureSuccessStatusCode();
                Guid attachment = Guid.NewGuid();
                using HttpResponseMessage uploaded = await UploadMaterialAsync(admin, session, $"{sourceLesson}/attachments/{attachment}",
                    "Examples.txt", [20, 21, 22]);
                uploaded.EnsureSuccessStatusCode();
                using HttpResponseMessage captions = await UploadSubtitlesAsync(admin, session, sourceLesson + "/subtitles",
                    "caption.srt", "en", "1\n00:00:01,000 --> 00:00:02,000\nHello.\n");
                captions.EnsureSuccessStatusCode();
                using HttpResponseMessage note = await SendAsync(admin, session, HttpMethod.Put, $"{sourceLesson}/notes/{Guid.NewGuid()}",
                    new { atMs = 1000, text = "This note is private" });
                note.EnsureSuccessStatusCode();

                string sharePath = $"/api/library/transfers/courses/{categoryId}/link";
                using HttpClient member = source.CreateBrowser();
                await CompleteOpenIdAsync(member, provider, "transfer-reader", "reader");
                using HttpResponseMessage denied = await SendAsync(member, await SessionAsync(member), HttpMethod.Post, sharePath);
                Assert.That(denied.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                using HttpResponseMessage share = await SendAsync(admin, session, HttpMethod.Post, sharePath);
                share.EnsureSuccessStatusCode();
                Uri link = new((await share.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!);
                using HttpClient exporter = source.CreateBrowser();
                using HttpResponseMessage privateExport = await exporter.GetAsync("/api/library/transfers/export/manifest");
                Assert.That(privateExport.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

                int interrupted = 0;
                int refuseAttachment = 0;
                int coverFault = 0;
                TaskCompletionSource cancelling = new(TaskCreationOptions.RunContinuationsAsynchronously);
                TaskCompletionSource releaseAttachment = new(TaskCreationOptions.RunContinuationsAsynchronously);
                int completions = 0;
                int releases = 0;
                TaskCompletionSource receiving = new(TaskCreationOptions.RunContinuationsAsynchronously);
                TaskCompletionSource continueVideo = new(TaskCreationOptions.RunContinuationsAsynchronously);
                ConcurrentQueue<string> resumed = new();
                WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
                builder.WebHost.UseUrls("http://127.0.0.1:0");
                await using WebApplication proxy = builder.Build();
                proxy.Run(async context =>
                {
                    if (context.Request.Path.Value!.EndsWith("/release", StringComparison.Ordinal)
                        && Interlocked.Increment(ref releases) == 1)
                    {
                        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                        return;
                    }
                    if (Volatile.Read(ref refuseAttachment) == 3
                        && context.Request.Path.Value!.Contains("/files/Cover/", StringComparison.Ordinal))
                    {
                        context.Response.ContentLength = image.Length;
                        await context.Response.Body.WriteAsync(image, context.RequestAborted);
                        return;
                    }
                    if (context.Request.Path.Value!.Contains("/files/Attachment/", StringComparison.Ordinal))
                    {
                        int fault = Volatile.Read(ref refuseAttachment);
                        if (fault == 1)
                        {
                            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                            return;
                        }
                        if (fault == 2)
                        {
                            cancelling.TrySetResult();
                            await releaseAttachment.Task.WaitAsync(TimeSpan.FromSeconds(30), context.RequestAborted);
                        }
                    }

                    if (context.Request.Path.Value!.Contains("/files/Video/", StringComparison.Ordinal))
                    {
                        receiving.TrySetResult();
                        await continueVideo.Task.WaitAsync(TimeSpan.FromSeconds(30), context.RequestAborted);
                    }

                    await RelayCourseExportAsync(context, exporter, resumed, () => Interlocked.Exchange(ref interrupted, 1) == 0,
                        () => Interlocked.Increment(ref completions) == 1, Volatile.Read(ref coverFault));
                });
                await proxy.StartAsync();
                string origin = proxy.Urls.Single();
                string remoteLink = new UriBuilder(origin) { Path = link.AbsolutePath, Fragment = link.Fragment }.Uri.AbsoluteUri;

                await using LectoryFactory destination = new(mediaRoot: root.CreateSubdirectory("target").FullName, importOrigin: origin);
                using HttpClient importer = destination.CreateBrowser();
                using HttpResponseMessage setup = await SendAsync(importer, await SessionAsync(importer), HttpMethod.Post, "/api/auth/setup",
                    new { username = "admin", password = Password });
                setup.EnsureSuccessStatusCode();
                JsonElement receiver = await SessionAsync(importer);
                const string transfers = "/api/library/transfers";
                string sourceAttachment = Directory.GetFiles(Path.Join(sourceMedia.FullName, "attachments", lesson.ToString("N")), "*.bin").Single();
                await VerifyLargeAttachmentPreviewAsync(importer, receiver, remoteLink, sourceAttachment);
                using HttpResponseMessage preview = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/preview", remoteLink);
                preview.EnsureSuccessStatusCode();
                TransferPreview summary = (await preview.Content.ReadFromJsonAsync<TransferPreview>())!;
                Assert.That(summary.Title, Is.EqualTo("Drawing"));
                Assert.That(summary.Author, Is.EqualTo("School"));
                Assert.That(summary.LessonCount, Is.EqualTo(4));
                Assert.That(summary.BlockCount, Is.EqualTo(1));
                Assert.That(await importer.GetFromJsonAsync<CourseDto[]>(library), Is.Empty);
                using HttpResponseMessage queued = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/imports", summary.Confirmation);
                Assert.That(queued.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
                Guid import = await ResultIdAsync(queued);
                using HttpResponseMessage repeat = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/imports", summary.Confirmation);
                Assert.That(await ResultIdAsync(repeat), Is.EqualTo(import));
                await receiving.Task.WaitAsync(TimeSpan.FromSeconds(20));
                ImportCard[] cards = (await importer.GetFromJsonAsync<ImportCard[]>(transfers + "/imports"))!;
                Assert.That(cards.Single().Id, Is.EqualTo(import));
                Assert.That(cards.Single().Progress.Title, Is.EqualTo("Drawing"));
                Assert.That(cards.Single().Progress.CurrentItem, Is.EqualTo("01. Video"));
                using HttpResponseMessage competing = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/preview", remoteLink);
                Assert.That(competing.StatusCode, Is.EqualTo(HttpStatusCode.Locked));
                Assert.That((await competing.Content.ReadFromJsonAsync<TransferFailure>())!.Kind, Is.EqualTo(TransferFailureKind.SourceReserved));
                continueVideo.SetResult();
                TransferProgress status = await WaitForCourseTransferAsync(importer, $"{transfers}/imports/{import}");
                Assert.That(status.Phase, Is.EqualTo(TransferPhase.Complete));
                Assert.That(status.CopiedBytes, Is.EqualTo(summary.TotalBytes));
                Assert.That(resumed, Is.Not.Empty);
                Assert.That((await importer.GetFromJsonAsync<CourseDto[]>(library))!.Single().Id, Is.EqualTo(import));
                Assert.That(import, Is.Not.EqualTo(categoryId));

                CourseShelfDto copied = (await importer.GetFromJsonAsync<CourseShelfDto>($"{library}/{import}"))!;
                Assert.That(copied.Course.Category, Is.EqualTo("Art"));
                Assert.That(copied.Course.Tags, Is.EqualTo(new[] { "Charcoal" }));
                Assert.That(copied.Course.Title, Is.EqualTo("Drawing"));
                Assert.That(copied.Course.AuthorName, Is.EqualTo("School"));
                Assert.That(copied.Course.Description, Is.EqualTo("Course details"));
                Assert.That(copied.Course.HasSensitiveContent, Is.True);
                Assert.That(await importer.GetByteArrayAsync($"{library}/{import}/cover"), Is.EqualTo(image));
                Assert.That(copied.Lessons.Select(item => item.BlockId), Is.All.EqualTo(copied.Blocks.Single().Id));
                LessonDto copiedVideo = copied.Lessons.Single(item => item.QuizVersion is null && !item.IsText && !item.IsAudio);
                Assert.That(copied.Lessons.Single(item => item.IsText).Description, Is.EqualTo("# Assignment"));
                LessonDto copiedAudio = copied.Lessons.Single(item => item.IsAudio);
                Assert.That(await importer.GetByteArrayAsync($"/api/library/lessons/{copiedAudio.Id}/video"), Is.EqualTo(audio));
                Assert.That(copiedVideo.Description, Is.EqualTo(description));
                Assert.That(copiedVideo.HasSensitiveContent, Is.True);
                Assert.That(copiedVideo.Id, Is.Not.EqualTo(lesson));
                string copiedPath = $"/api/library/lessons/{copiedVideo.Id}";
                Assert.That(await importer.GetByteArrayAsync(copiedPath + "/video"), Is.EqualTo(video));
                Assert.That(copiedVideo.CoverVersion, Is.Not.Null);
                Assert.That(await importer.GetByteArrayAsync(copiedPath + "/preview"), Is.EqualTo(image));
                LessonAttachmentDto attachmentCopy = (await importer.GetFromJsonAsync<LessonAttachmentDto[]>(copiedPath + "/attachments"))!.Single();
                Assert.That(attachmentCopy.Name, Is.EqualTo("Examples.txt"));
                Assert.That(await importer.GetByteArrayAsync($"{copiedPath}/attachments/{attachmentCopy.Id}"), Is.EqualTo(new byte[] { 20, 21, 22 }));
                LessonSubtitleTrackDto track = (await importer.GetFromJsonAsync<LessonSubtitleTrackDto[]>(copiedPath + "/subtitles"))!.Single();
                Assert.That(await importer.GetStringAsync($"{copiedPath}/subtitles/{track.Language}/{track.Fingerprint}.vtt"), Does.Contain("Hello."));
                Assert.That(await importer.GetFromJsonAsync<LessonNoteDto[]>(copiedPath + "/notes"), Is.Empty);
                LessonDto copiedQuiz = copied.Lessons.Single(item => item.QuizVersion is not null);
                string quizUrl = $"/api/library/lessons/{copiedQuiz.Id}/quiz/{copiedQuiz.QuizVersion}";
                Assert.That(await importer.GetByteArrayAsync(quizUrl + "/image?name=images%2Fanswer.avif"), Is.EqualTo(image));
                using HttpResponseMessage passed = await SendAsync(importer, receiver, HttpMethod.Post, quizUrl + "/grade", new[] { new[] { 0 } });
                Assert.That((await passed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("correct").GetInt32(), Is.EqualTo(1));
                using HttpResponseMessage consumed = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/preview", remoteLink);
                Assert.That(consumed.StatusCode, Is.EqualTo(HttpStatusCode.Gone));
                Assert.That(await importer.GetFromJsonAsync<ImportCard[]>(transfers + "/imports"), Is.Empty);
                string receipt = Path.Join(root.FullName, "target", ".course-imports", import.ToString("N"), "ack-attempt");
                for (int attempt = 0; Volatile.Read(ref completions) == 0 && attempt < 100; attempt++)
                {
                    await Task.Delay(100);
                }
                Assert.That(Volatile.Read(ref completions), Is.EqualTo(1));
                File.SetLastWriteTimeUtc(receipt, DateTime.UtcNow.AddMinutes(-2));
                for (int attempt = 0; Volatile.Read(ref completions) < 2 && attempt < 150; attempt++)
                {
                    await Task.Delay(100);
                }
                Assert.That(Volatile.Read(ref completions), Is.GreaterThanOrEqualTo(2));
                using HttpResponseMessage fresh = await SendAsync(admin, session, HttpMethod.Post, sharePath);
                Uri freshLink = new((await fresh.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!);
                remoteLink = new UriBuilder(origin) { Path = freshLink.AbsolutePath, Fragment = freshLink.Fragment }.Uri.AbsoluteUri;
                Volatile.Write(ref refuseAttachment, 1);
                using HttpResponseMessage secondPreview = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/preview", remoteLink);
                string confirmation = (await secondPreview.Content.ReadFromJsonAsync<TransferPreview>())!.Confirmation;
                using HttpResponseMessage secondQueue = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/imports", confirmation);
                Guid failed = await ResultIdAsync(secondQueue);
                TransferProgress failedStatus = await WaitForCourseTransferAsync(importer, $"{transfers}/imports/{failed}");
                Assert.That(failedStatus.Phase, Is.EqualTo(TransferPhase.Failed));
                Assert.That((await importer.GetFromJsonAsync<CourseDto[]>(library))!.Single().Id, Is.EqualTo(import));
                Assert.That(failedStatus.Failure?.Kind, Is.EqualTo(TransferFailureKind.SourceHttp));
                Assert.That(failedStatus.Failure?.HttpStatus, Is.EqualTo(503));
                Assert.That(failedStatus.CurrentItem, Is.EqualTo("Examples.txt"));
                Assert.That(failedStatus.CanRetry, Is.True);
                Assert.That(failedStatus.CopiedBytes, Is.GreaterThan(0));
                string retryFolder = Path.Join(root.FullName, "target", ".course-imports", failed.ToString("N"));
                Assert.That(Directory.GetFiles(retryFolder, "*.part"), Is.Not.Empty);
                Volatile.Write(ref refuseAttachment, 0);
                using HttpResponseMessage retry = await SendAsync(importer, receiver, HttpMethod.Post, $"{transfers}/imports/{failed}/retry");
                Assert.That(retry.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
                Assert.That((await WaitForCourseTransferAsync(importer, $"{transfers}/imports/{failed}")).CourseId, Is.EqualTo(failed));
                using HttpResponseMessage protectCompleted = await SendAsync(importer, receiver, HttpMethod.Delete, $"{transfers}/imports/{failed}");
                Assert.That(protectCompleted.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));

                using HttpResponseMessage cancelShare = await SendAsync(admin, session, HttpMethod.Post, sharePath);
                Uri cancelLink = new((await cancelShare.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!);
                string cancelRemote = new UriBuilder(origin) { Path = cancelLink.AbsolutePath, Fragment = cancelLink.Fragment }.Uri.AbsoluteUri;
                using HttpResponseMessage cancelPreview = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/preview", cancelRemote);
                string cancelTicket = (await cancelPreview.Content.ReadFromJsonAsync<TransferPreview>())!.Confirmation;
                Volatile.Write(ref refuseAttachment, 2);
                using HttpResponseMessage cancelQueue = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/imports", cancelTicket);
                Guid unfinished = await ResultIdAsync(cancelQueue);
                await cancelling.Task.WaitAsync(TimeSpan.FromSeconds(25));
                string unfinishedUrl = $"{transfers}/imports/{unfinished}";
                try
                {
                    using HttpResponseMessage cancelled = await SendAsync(importer, receiver, HttpMethod.Delete, unfinishedUrl);
                    Assert.That(cancelled.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
                    Assert.That((await importer.GetFromJsonAsync<TransferProgress>(unfinishedUrl))!.Phase, Is.EqualTo(TransferPhase.Removing));
                }
                finally
                {
                    releaseAttachment.TrySetResult();
                }

                using CancellationTokenSource cancellationWait = new(TimeSpan.FromSeconds(25));
                while (true)
                {
                    using HttpResponseMessage removedImport = await importer.GetAsync(unfinishedUrl, cancellationWait.Token);
                    if (removedImport.StatusCode == HttpStatusCode.NotFound)
                    {
                        break;
                    }
                    await Task.Delay(100, cancellationWait.Token);
                }

                Assert.That(await importer.GetFromJsonAsync<ImportCard[]>(transfers + "/imports"), Is.Empty);
                Assert.That(Directory.GetFiles(Path.Join(root.FullName, "target", ".course-imports", unfinished.ToString("N")), "*.part"), Is.Empty);
                Assert.That(Directory.Exists(Path.Join(root.FullName, "target", "courses", unfinished.ToString("N"))), Is.False);
                Assert.That((await importer.GetFromJsonAsync<CourseDto[]>(library))!.Select(course => course.Id), Is.EquivalentTo(new[] { import, failed }));
                Volatile.Write(ref refuseAttachment, 0);
                string removedFolder = Path.Join(root.FullName, "target", ".course-imports", unfinished.ToString("N"));
                await VerifyImportLinkReleasedAsync(importer, receiver, cancelRemote, cancelTicket, removedFolder);

                using HttpResponseMessage coverShare = await SendAsync(admin, session, HttpMethod.Post, sharePath);
                Uri coverShareLink = new((await coverShare.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!);
                string coverRemote = new UriBuilder(origin) { Path = coverShareLink.AbsolutePath, Fragment = coverShareLink.Fragment }.Uri.AbsoluteUri;
                using HttpResponseMessage coverPreview = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/preview", coverRemote);
                string coverTicket = (await coverPreview.Content.ReadFromJsonAsync<TransferPreview>())!.Confirmation;
                Volatile.Write(ref refuseAttachment, 3);
                using HttpResponseMessage coverQueue = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/imports", coverTicket);
                Guid coverImport = await ResultIdAsync(coverQueue);
                string coverImportUrl = $"{transfers}/imports/{coverImport}";
                TransferProgress coverFailure = await WaitForCourseTransferAsync(importer, coverImportUrl);
                Assert.That(coverFailure.Failure?.Kind, Is.EqualTo(TransferFailureKind.InvalidRevision));
                Assert.That(coverFailure.CurrentItem, Is.EqualTo("cover.avif"));
                Volatile.Write(ref refuseAttachment, 0);
                string coverFolder = Path.Join(root.FullName, "target", ".course-imports", coverImport.ToString("N"));
                await VerifyCoverRetryAsync(importer, receiver, coverImportUrl, coverFolder, image.Length,
                    mode => Volatile.Write(ref coverFault, mode));

                using HttpResponseMessage extra = await SendAsync(admin, session, HttpMethod.Post, sharePath);
                Uri unused = new((await extra.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!);
                string secret = unused.Fragment["#import=".Length..];
                string[] receivers = [new string('A', 64), new string('B', 64)];
                HttpStatusCode[] results = await Task.WhenAll(receivers.Select(key => ExportRequestAsync(exporter, "claim", secret, key)));
                Assert.That(results, Is.EquivalentTo(new[] { HttpStatusCode.NoContent, HttpStatusCode.Locked }));
                string winner = receivers[Array.IndexOf(results, HttpStatusCode.NoContent)];
                string other = receivers.Single(key => key != winner);
                Assert.That(await ExportRequestAsync(exporter, "release", secret, other), Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(await ExportRequestAsync(exporter, "claim", secret, other), Is.EqualTo(HttpStatusCode.Locked));
                Assert.That(await ExportRequestAsync(exporter, "complete", secret, other), Is.EqualTo(HttpStatusCode.Locked));
                Assert.That(await ExportRequestAsync(exporter, "complete", secret, winner), Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(await ExportRequestAsync(exporter, "release", secret, winner), Is.EqualTo(HttpStatusCode.NoContent));
                using HttpResponseMessage own = await SendAsync(admin, session, HttpMethod.Post, sharePath);
                string ownUrl = (await own.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!;
                using HttpResponseMessage localPreview = await SendAsync(admin, session, HttpMethod.Post, transfers + "/preview", ownUrl);
                localPreview.EnsureSuccessStatusCode();
                string localTicket = (await localPreview.Content.ReadFromJsonAsync<TransferPreview>())!.Confirmation;
                using HttpResponseMessage localQueue = await SendAsync(admin, session, HttpMethod.Post, transfers + "/imports", localTicket);
                Guid localId = await ResultIdAsync(localQueue);
                Assert.That((await WaitForCourseTransferAsync(admin, $"{transfers}/imports/{localId}")).Phase, Is.EqualTo(TransferPhase.Complete));
                CourseShelfDto localCopy = (await admin.GetFromJsonAsync<CourseShelfDto>($"{library}/{localId}"))!;
                Assert.That(localCopy.Lessons.Length, Is.EqualTo(4));
                Guid localVideo = localCopy.Lessons.Single(item => item.QuizVersion is null && !item.IsText && !item.IsAudio).Id;
                Assert.That(await admin.GetByteArrayAsync($"/api/library/lessons/{localVideo}/video"), Is.EqualTo(video));
                using CancellationTokenSource acknowledgementTimeout = new(TimeSpan.FromSeconds(10));
                while (true)
                {
                    using HttpResponseMessage expiredLocal = await SendAsync(admin, session, HttpMethod.Post, transfers + "/preview", ownUrl);
                    if (expiredLocal.StatusCode != HttpStatusCode.Locked)
                    {
                        Assert.That(expiredLocal.StatusCode, Is.EqualTo(HttpStatusCode.Gone));
                        break;
                    }

                    await Task.Delay(200, acknowledgementTimeout.Token);
                }

                string copyUrl = $"{library}/{localId}?includeLessons=true";
                using HttpResponseMessage deniedDelete = await SendAsync(member, await SessionAsync(member), HttpMethod.Delete, copyUrl);
                Assert.That(deniedDelete.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                using HttpResponseMessage copyNote = await SendAsync(admin, session, HttpMethod.Put,
                    $"/api/library/lessons/{localVideo}/notes/{Guid.NewGuid()}", new { atMs = 0, text = "Copy note" });
                copyNote.EnsureSuccessStatusCode();
                using HttpResponseMessage deletion = await SendAsync(admin, session, HttpMethod.Delete, copyUrl);
                Assert.That(deletion.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(Directory.Exists(Path.Join(sourceMedia.FullName, "courses", localId.ToString("N"))), Is.False);
                Assert.That(Directory.Exists(Path.Join(sourceMedia.FullName, "attachments", localVideo.ToString("N"))), Is.False);
                Assert.That((await admin.GetFromJsonAsync<CourseDto[]>(library))!.Single().Id, Is.EqualTo(categoryId));
                Assert.That(await admin.GetByteArrayAsync(sourceLesson + "/video"), Is.EqualTo(video));
                Assert.That(await admin.GetByteArrayAsync(sourceCourse + "/cover"), Is.EqualTo(image));
                Assert.That((await admin.GetFromJsonAsync<LessonNoteDto[]>(sourceLesson + "/notes"))!.Single().Text, Is.EqualTo("This note is private"));

                await using WebApplicationFactory<Program> replacement = source.ReplaceContainer();
                using HttpClient restarted = source.CreateBrowser(replacement);
                Assert.That(await ExportRequestAsync(restarted, "claim", secret, winner), Is.EqualTo(HttpStatusCode.NotFound));
                Assert.That(await ExportRequestAsync(restarted, "complete", secret, winner), Is.EqualTo(HttpStatusCode.NoContent));
                await proxy.StopAsync();
            }
            finally
            {
                root.Delete(recursive: true);
            }
        }

        private static async Task<HttpStatusCode> ExportRequestAsync(HttpClient client, string action, string token, string receiver)
        {
            using HttpRequestMessage request = new(HttpMethod.Post, "/api/library/transfers/export/" + action);
            request.Headers.Authorization = new("Bearer", token);
            request.Headers.Add("X-Lectory-Import-Key", receiver);
            using HttpResponseMessage response = await client.SendAsync(request);
            return response.StatusCode;
        }

        private static async Task<Guid> AddTransferQuizAsync(HttpClient browser, JsonElement session, string courseUrl, byte[] image)
        {
            byte[] definition = JsonSerializer.SerializeToUtf8Bytes(new
            {
                title = "02. Quiz",
                questions = new[] { new { text = "Select the photo", choices = new object[] {
                    new { image = "images/answer.avif" }, new { text = "Other" } },
                    correct = new[] { 0 } } },
            });
            using MemoryStream bytes = new();
            using (ZipArchive archive = new(bytes, ZipArchiveMode.Create, leaveOpen: true))
            {
                await using (Stream entry = await archive.CreateEntry("quiz.json").OpenAsync())
                {
                    await entry.WriteAsync(definition);
                }

                await using Stream photo = await archive.CreateEntry("images/answer.avif").OpenAsync();
                await photo.WriteAsync(image);
            }

            using HttpRequestMessage request = new(HttpMethod.Post, courseUrl + "/quizzes");
            request.Headers.Add("X-CSRF-Token", session.GetProperty("requestToken").GetString());
            MultipartFormDataContent form = new();
            form.Add(new ByteArrayContent(bytes.ToArray()), "file", "quiz.zip");
            request.Content = form;
            using HttpResponseMessage response = await browser.SendAsync(request);
            return await ResultIdAsync(response);
        }

        private static async Task<Guid> ResultIdAsync(HttpResponseMessage response)
        {
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }
    }
}
