// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Quartz.Extensions;
using Lectory.Server;
using Lectory.Server.Database;
using Lectory.Server.Handlers.Admin;
using Lectory.Server.Handlers.Library;
using Lectory.Server.Jobs;
using Lectory.Server.Models;
using Lectory.Server.Services;
using Mediana.Containers.Mp3;
using Mediana.Core.Memory;
using Mediana.IO;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Quartz;

namespace Lectory.Tests
{
    public class WhisperQueueTests
    {
        [Test]
        public async Task ExtractsAc3AndReturnsItsOffsetInTheVideo()
        {
            DirectoryInfo directory = Directory.CreateTempSubdirectory("lectory-extract-");
            try
            {
                string input = Path.Join(TestContext.CurrentContext.TestDirectory, "Media", "delayed-ac3.mp4");
                string output = Path.Join(directory.FullName, "audio.mp3");
                long? offset = await WhisperAudioExtractor.ExtractAsync(new(input, "video/mp4"), output, default);
                Assert.That(offset, Is.InRange(2950L, 3050L));
                Assert.That(new FileInfo(output).Length, Is.Positive);
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }

        [Test]
        public async Task SplitKeepsEveryAudioFrameAndOffsetsTheSecondPart()
        {
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-split-");
            try
            {
                string input = Path.Join(TestContext.CurrentContext.TestDirectory, "Media", "audio.m4a");
                string path = Path.Join(media.FullName, "lesson.mp3");
                Assert.That(await WhisperAudioExtractor.ExtractAsync(new(input, "audio/mp4"), path, default), Is.Not.Null);
                (string Path, long OffsetMs)[] parts = await WhisperAudioExtractor.SplitAsync(path, media, default);
                Assert.That(parts, Has.Length.EqualTo(2));
                Assert.That(parts[0].OffsetMs, Is.Zero);
                long total = await DurationAsync(path);
                long first = await DurationAsync(parts[0].Path);
                Assert.That(first, Is.Positive);
                Assert.That(parts[1].OffsetMs, Is.EqualTo(first));
                Assert.That(first + await DurationAsync(parts[1].Path), Is.EqualTo(total));
            }
            finally
            {
                media.Delete(recursive: true);
            }

            static async Task<long> DurationAsync(string path)
            {
                await using RandomAccessStreamByteSource source = new(File.OpenRead(path));
                await using Mp3Reader reader = await Mp3Reader.OpenAsync(source, new MediaBufferAllocator(1024 * 1024));
                Assert.That(reader.FirstFrame.SampleRate, Is.EqualTo(16_000));
                Assert.That(reader.FirstFrame.ChannelCount, Is.EqualTo(1));
                long frames = 0;
                while (await reader.ReadPacketAsync() is { } packet)
                {
                    packet.Dispose();
                    frames++;
                }
                return frames * reader.FirstFrame.SamplesPerFrame * 1000 / reader.FirstFrame.SampleRate;
            }
        }

        [Test]
        public async Task ScheduledRunRecoversQueuedWorkButDoesNotRepeatInterruptedLessons()
        {
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-restart-");
            try
            {
                const string path = "lesson.mp4";
                File.Copy(Path.Join(TestContext.CurrentContext.TestDirectory, "Media", path), Path.Join(media.FullName, path));
                await using LectoryFactory factory = new(mediaRoot: media.FullName);
                Course course = new() { Title = "Course" };
                Lesson interrupted = new() { Course = course, Title = "Interrupted", VideoPath = path };
                Lesson queued = new() { Course = course, Title = "Queued", VideoPath = path };
                await using (WebApplicationFactory<Program> first = factory.ReplaceContainer())
                {
                    await using AsyncServiceScope scope = first.Services.CreateAsyncScope();
                    IServiceProvider services = scope.ServiceProvider;
                    IScheduler scheduler = await services.GetRequiredService<ISchedulerFactory>().GetScheduler();
                    await scheduler.Standby();
                    LectoryDbContext db = services.GetRequiredService<LectoryDbContext>();
                    db.Lessons.AddRange(interrupted, queued);
                    await db.SaveChangesAsync();
                    string revision = services.GetRequiredService<MediaLibrary>().FindFile(path)!.ReadVideoRevision(path);
                    WhisperLog log = services.GetRequiredService<WhisperLog>();
                    await log.WriteAsync(interrupted.Id, revision, WhisperLogStatus.Processing, default);
                    await log.WriteAsync(queued.Id, revision, WhisperLogStatus.Failed, default);
                    WhisperLessonResult entry = await db.WhisperLessonResults.AsNoTracking().SingleAsync(item => item.LessonId == queued.Id);
                    await services.GetRequiredService<WhisperSettingsStore>().WriteAsync(new("http://whisper", "large-v3", ""), default);
                    LibraryWriteStatus retry = await services.GetRequiredService<IMediator>()
                        .Send(new RetryWhisperLesson(queued.Id, new(entry.UpdatedAt, "ru")), default);
                    Assert.That(retry, Is.EqualTo(LibraryWriteStatus.Saved));
                }

                await using WebApplicationFactory<Program> restarted = factory.ReplaceContainer();
                await using AsyncServiceScope run = restarted.Services.CreateAsyncScope();
                ISchedulerFactory quartz = run.ServiceProvider.GetRequiredService<ISchedulerFactory>();
                await quartz.TriggerJobAsync<WhisperSubtitleJob>();
                WhisperLog history = run.ServiceProvider.GetRequiredService<WhisperLog>();
                using CancellationTokenSource wait = new(TimeSpan.FromSeconds(15));
                WhisperLogEntry[] results = await history.ReadAsync(wait.Token);
                while (results.Any(item => item.Status is WhisperLogStatus.Queued or WhisperLogStatus.Processing))
                {
                    await Task.Delay(50, wait.Token);
                    results = await history.ReadAsync(wait.Token);
                }
                Assert.That(results.Single(item => item.LessonId == queued.Id).Status, Is.EqualTo(WhisperLogStatus.NoAudio));
                Assert.That(results.Single(item => item.LessonId == interrupted.Id).Status, Is.EqualTo(WhisperLogStatus.Interrupted));
            }
            finally
            {
                media.Delete(recursive: true);
            }
        }

        [TestCase(WhisperLogStatus.NoSpeech, false)]
        [TestCase(WhisperLogStatus.UncertainSpeech, false)]
        [TestCase(WhisperLogStatus.NoSpeech, true)]
        public async Task VideoOnlyLessonsDoNotUseTheBatchAndAReplacementIsCheckedAgain(WhisperLogStatus expected, bool serviceUnavailable)
        {
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-queue-");
            try
            {
                string fixtures = Path.Join(TestContext.CurrentContext.TestDirectory, "Media");
                string videoPath = Path.Join(media.FullName, "lesson.mp4");
                File.Copy(Path.Join(fixtures, "lesson.mp4"), videoPath);
                File.Copy(Path.Join(fixtures, "audio.m4a"), Path.Join(media.FullName, "audio.m4a"));
                string firstResponse = expected switch
                {
                    WhisperLogStatus.NoSpeech => """{"language":"ru","segments":[]}""",
                    WhisperLogStatus.UncertainSpeech => """
                        {"language":"en","duration":33.804,
                         "segments":[{"start":4.52,"end":4.9,"text":" Thank you.","no_speech_prob":0.6675}],
                         "words":[{"start":4.52,"end":4.78,"word":" Thank"},{"start":4.78,"end":4.9,"word":" you."}]}
                        """,
                    _ => throw new ArgumentOutOfRangeException(nameof(expected)),
                };
                int requests = 0;
                WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
                builder.WebHost.UseTestServer();
                await using WebApplication whisper = builder.Build();
                whisper.Run(async context =>
                {
                    IFormCollection form = await context.Request.ReadFormAsync();
                    IFormFile file = form.Files.GetFile("file")!;
                    Assert.That(file.ContentType, Is.EqualTo("audio/mpeg"));
                    Assert.That(file.Length, Is.Positive);
                    requests++;
                    if (serviceUnavailable && requests == 1)
                    {
                        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                        return;
                    }
                    if (requests == (serviceUnavailable ? 2 : 1))
                    {
                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsync(firstResponse);
                        return;
                    }
                    await context.Response.WriteAsJsonAsync(new { language = "ru", segments = new[] { new { start = 0, end = 1, text = "Урок" } } });
                });
                await whisper.StartAsync();
                await using LectoryFactory factory = new(mediaRoot: media.FullName);
                await using WebApplicationFactory<Program> host = factory.WithWebHostBuilder(builder =>
                    builder.ConfigureTestServices(services => services.AddHttpClient<WhisperClient>()
                        .ConfigurePrimaryHttpMessageHandler(whisper.GetTestServer().CreateHandler)));
                await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
                IServiceProvider services = scope.ServiceProvider;
                IScheduler scheduler = await services.GetRequiredService<ISchedulerFactory>().GetScheduler();
                await scheduler.Standby();
                LectoryDbContext db = services.GetRequiredService<LectoryDbContext>();
                Course course = new() { Title = "Course" };
                Lesson failed = new() { Course = course, Title = "Previous failure", VideoPath = "audio.m4a" };
                db.Lessons.Add(failed);
                await db.SaveChangesAsync();
                WhisperLog history = services.GetRequiredService<WhisperLog>();
                string revision = services.GetRequiredService<MediaLibrary>().FindFile("audio.m4a")!.ReadVideoRevision("audio.m4a");
                await history.WriteAsync(failed.Id, revision, WhisperLogStatus.Failed, default);
                Lesson video = new() { Course = course, Title = "Video", VideoPath = "lesson.mp4" };
                db.Lessons.Add(video);
                await db.SaveChangesAsync();
                Lesson audio = new() { Course = course, Title = "Audio", VideoPath = "audio.m4a" };
                db.Lessons.Add(audio);
                await db.SaveChangesAsync();
                await services.GetRequiredService<WhisperSettingsStore>().WriteAsync(new("http://whisper", "large-v3", "", 1), default);

                int attempts = 1;
                if (serviceUnavailable)
                {
                    await RunAsync();
                    WhisperLogEntry deferred = (await history.ReadAsync(default)).Single(item => item.LessonId == audio.Id);
                    Assert.That(deferred.Status, Is.EqualTo(WhisperLogStatus.Skipped));
                    Assert.That(requests, Is.EqualTo(1));
                    attempts++;
                }
                await RunAsync();
                WhisperLogEntry[] log = await history.ReadAsync(default);
                Assert.That(log.Single(item => item.LessonId == failed.Id).Status, Is.EqualTo(WhisperLogStatus.Failed));
                Assert.That(log.Single(item => item.LessonId == video.Id).Status, Is.EqualTo(WhisperLogStatus.NoAudio));
                Assert.That(log.Single(item => item.LessonId == audio.Id).Status, Is.EqualTo(expected));
                Assert.That(await db.LessonSubtitleSegments.AnyAsync(item => item.LessonId == audio.Id), Is.False);
                Assert.That(requests, Is.EqualTo(attempts));

                await RunAsync();
                Assert.That(await db.LessonSubtitleSegments.AnyAsync(item => item.LessonId == failed.Id), Is.False);
                Assert.That(await history.ReadAsync(default), Is.EqualTo(log));
                Assert.That(requests, Is.EqualTo(attempts));
                File.Copy(Path.Join(fixtures, "audio.m4a"), videoPath, overwrite: true);
                await RunAsync();
                Assert.That(requests, Is.EqualTo(attempts + 1));
                Assert.That(await db.LessonSubtitleSegments.CountAsync(item => item.LessonId == video.Id), Is.EqualTo(1));

                async Task RunAsync()
                {
                    await using AsyncServiceScope run = host.Services.CreateAsyncScope();
                    await run.ServiceProvider.GetRequiredService<IMediator>().Send(new GenerateWhisperSubtitles(), default);
                }
            }
            finally
            {
                media.Delete(recursive: true);
            }
        }
    }
}
