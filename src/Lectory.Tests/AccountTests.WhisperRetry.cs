// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Lectory.Server;
using Lectory.Server.Database;
using Lectory.Server.Handlers.Library;
using Lectory.Server.Models;
using Lectory.Server.Models.Dto;
using Lectory.Server.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Quartz;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        [Test]
        public async Task RetryTargetsOneLessonAndPreservesSubtitlesUntilSuccessfulReplacement()
        {
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-retry-");
            try
            {
                File.Copy(Path.Join(TestContext.CurrentContext.TestDirectory, "Media", "audio.m4a"), Path.Join(media.FullName, "audio.m4a"));
                WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
                builder.WebHost.UseTestServer();
                await using WebApplication whisper = builder.Build();
                List<string?> languages = [];
                whisper.Run(async context =>
                {
                    IFormCollection form = await context.Request.ReadFormAsync();
                    languages.Add(form["language"].SingleOrDefault());
                    if (languages.Count == 2)
                    {
                        context.Response.StatusCode = StatusCodes.Status400BadRequest;
                        return;
                    }
                    WhisperSegment[] segments = languages.Count == 3 ? [] : [new(0, 1, "Introduction")];
                    await context.Response.WriteAsJsonAsync(new WhisperTranscript("en", segments, null));
                });
                await whisper.StartAsync();
                await using LectoryFactory factory = new(mediaRoot: media.FullName);
                await using WebApplicationFactory<Program> host = factory.WithWebHostBuilder(builder =>
                    builder.ConfigureTestServices(services => services.AddHttpClient<WhisperClient>()
                        .ConfigurePrimaryHttpMessageHandler(whisper.GetTestServer().CreateHandler)));
                using HttpClient admin = factory.CreateBrowser(host);
                using HttpResponseMessage setup = await SendAsync(admin, await SessionAsync(admin), HttpMethod.Post,
                    "/api/auth/setup", new { username = "admin", password = Password });
                setup.EnsureSuccessStatusCode();
                JsonElement session = await SessionAsync(admin);
                IScheduler scheduler = await host.Services.GetRequiredService<ISchedulerFactory>().GetScheduler();
                await scheduler.Standby();
                await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
                IServiceProvider services = scope.ServiceProvider;
                LectoryDbContext db = services.GetRequiredService<LectoryDbContext>();
                Course course = new() { Title = "Course" };
                Lesson lesson = new() { Course = course, Title = "Lecture", VideoPath = "audio.m4a" };
                db.Lessons.Add(lesson);
                await db.SaveChangesAsync();
                await services.GetRequiredService<WhisperSettingsStore>().WriteAsync(new("http://whisper", "large-v3", "", 10), default);
                await ScanAsync();
                string log = "/api/admin/whisper/log";
                string retry = $"{log}/{lesson.Id}/retry";
                string subtitles = $"/api/library/lessons/{lesson.Id}/subtitles";
                WhisperLogEntry saved = await EntryAsync();
                Assert.That(saved.Status, Is.EqualTo(WhisperLogStatus.Saved));
                Assert.That(saved.Language, Is.EqualTo("en"));
                LessonSubtitleTrackDto original = (await TracksAsync()).Single();
                WhisperLog history = services.GetRequiredService<WhisperLog>();
                IQueryable<WhisperLessonResult> result = db.WhisperLessonResults.Where(item => item.LessonId == lesson.Id);
                WhisperLessonResult legacy = await result.SingleAsync();
                Guid? generatedTrackId = legacy.GeneratedTrackId;
                Assert.That(generatedTrackId, Is.Not.Null);
                using HttpResponseMessage competing = await UploadSubtitlesAsync(admin, session, subtitles, "Whisper.vtt", "en",
                    "WEBVTT\n\n00:00.000 --> 00:01.000\nAnother version\n");
                competing.EnsureSuccessStatusCode();
                LessonSubtitleTrackDto duplicateName = (await TracksAsync()).Single(item => item.Fingerprint != original.Fingerprint);
                legacy.GeneratedTrackId = null;
                await db.SaveChangesAsync();
                Assert.That(await history.BindExistingTracksAsync(default), Is.Zero);
                using HttpResponseMessage removed = await SendAsync(admin, session, HttpMethod.Delete, SubtitleMutationUrl(subtitles, duplicateName));
                removed.EnsureSuccessStatusCode();
                Assert.That(await history.BindExistingTracksAsync(default), Is.EqualTo(1));
                Assert.That(await history.BindExistingTracksAsync(default), Is.Zero);
                Assert.That(await result.Select(item => item.GeneratedTrackId).SingleAsync(), Is.EqualTo(generatedTrackId));
                string revision = (await result.AsNoTracking().SingleAsync()).MediaRevision;
                await history.WriteAsync(lesson.Id, revision, WhisperLogStatus.Skipped, default);
                saved = await EntryAsync();
                using HttpResponseMessage manual = await UploadSubtitlesAsync(admin, session, subtitles, "manual.srt", "fr",
                    "1\n00:00:00,000 --> 00:00:01,000\nBonjour\n");
                manual.EnsureSuccessStatusCode();
                LessonSubtitleTrackDto translation = (await TracksAsync()).Single(item => item.Language == "fr");
                db.Lessons.Add(new Lesson { Course = course, Title = "Unrelated", VideoPath = "audio.m4a" });
                await db.SaveChangesAsync();

                Assert.That(await PostAsync(saved, "zz"), Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(await PostAsync(saved, "ru"), Is.EqualTo(HttpStatusCode.Accepted));
                Assert.That(await PostAsync(saved, "ru"), Is.EqualTo(HttpStatusCode.Conflict));
                Assert.That((await EntryAsync()).Status, Is.EqualTo(WhisperLogStatus.Queued));
                await scheduler.Start();
                WhisperLogEntry failed = await WaitForAsync(WhisperLogStatus.Failed);
                Assert.That(await TracksAsync(), Is.EquivalentTo(new[] { original, translation }));
                Assert.That(await PostAsync(failed, null), Is.EqualTo(HttpStatusCode.Accepted));
                WhisperLogEntry empty = await WaitForAsync(WhisperLogStatus.NoSpeech);
                Assert.That(await TracksAsync(), Is.EquivalentTo(new[] { original, translation }));
                Assert.That(await PostAsync(empty, "ru"), Is.EqualTo(HttpStatusCode.Accepted));
                WhisperLogEntry replaced = await WaitForAsync(WhisperLogStatus.Saved);
                Assert.That(replaced.Language, Is.EqualTo("ru"));
                LessonSubtitleTrackDto[] tracks = await TracksAsync();
                Assert.That(tracks, Has.Length.EqualTo(2));
                Assert.That(tracks, Does.Contain(translation));
                LessonSubtitleTrackDto russian = tracks.Single(item => item.Language == "ru");
                Assert.That(russian.Fingerprint, Is.EqualTo(original.Fingerprint));
                string existingVtt = await admin.GetStringAsync($"{subtitles}/{russian.Language}/{russian.Fingerprint}.vtt");
                using HttpResponseMessage edited = await UploadSubtitlesAsync(admin, session,
                    SubtitleMutationUrl(subtitles, russian), "Whisper.vtt", "ru", existingVtt, HttpMethod.Put);
                edited.EnsureSuccessStatusCode();
                Assert.That(await PostAsync(await EntryAsync(), "en"), Is.EqualTo(HttpStatusCode.Conflict));
                Assert.That((await TracksAsync()).Single(item => item.Language == "ru"), Is.EqualTo(russian));
                Assert.That(languages, Is.EqualTo(new string?[] { null, "ru", null, "ru" }));

                async Task ScanAsync()
                {
                    await using AsyncServiceScope run = host.Services.CreateAsyncScope();
                    await run.ServiceProvider.GetRequiredService<IMediator>().Send(new GenerateWhisperSubtitles(), default);
                }

                async Task<WhisperLogEntry> EntryAsync() =>
                    (await admin.GetFromJsonAsync<WhisperLogEntry[]>(log))!.Single(item => item.LessonId == lesson.Id);

                async Task<LessonSubtitleTrackDto[]> TracksAsync() => (await admin.GetFromJsonAsync<LessonSubtitleTrackDto[]>(subtitles))!;

                async Task<HttpStatusCode> PostAsync(WhisperLogEntry entry, string? language)
                {
                    using HttpResponseMessage result = await SendAsync(admin, session, HttpMethod.Post, retry, new { entry.At, language });
                    return result.StatusCode;
                }

                async Task<WhisperLogEntry> WaitForAsync(WhisperLogStatus expected)
                {
                    using CancellationTokenSource wait = new(TimeSpan.FromSeconds(15));
                    WhisperLogEntry entry = await EntryAsync();
                    while (entry.Status is WhisperLogStatus.Queued or WhisperLogStatus.Processing)
                    {
                        await Task.Delay(50, wait.Token);
                        entry = await EntryAsync();
                    }
                    Assert.That(entry.Status, Is.EqualTo(expected), entry.Detail);
                    return entry;
                }
            }
            finally
            {
                media.Delete(recursive: true);
            }
        }
    }
}
