// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server;
using Lectory.Server.Database;
using Lectory.Server.Models.Dto;
using Microsoft.AspNetCore.Mvc.Testing;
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
        public async Task CourseCleanupResumesAndPreservesSharedAndExternalVideos()
        {
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-course-removal-");
            try
            {
                await using LectoryFactory host = new(mediaRoot: media.FullName);
                using HttpClient browser = host.CreateBrowser();
                using HttpResponseMessage setup = await SendAsync(browser, await SessionAsync(browser), HttpMethod.Post, "/api/auth/setup",
                    new { username = "admin", password = Password });
                setup.EnsureSuccessStatusCode();
                JsonElement auth = await SessionAsync(browser);
                const string shelf = "/api/library/categories";
                using HttpResponseMessage first = await SendAsync(browser, auth, HttpMethod.Post, shelf, new { title = "Course" });
                Guid original = await ResultIdAsync(first);
                using HttpResponseMessage next = await SendAsync(browser, auth, HttpMethod.Post, shelf, new { title = "Course" });
                Guid copy = await ResultIdAsync(next);
                JsonElement catalog = await browser.GetFromJsonAsync<JsonElement>(shelf);
                Assert.That(catalog.EnumerateArray().All(item => item.GetProperty("createdAt").GetDateTime().Year >= 2020), Is.True);

                byte[] bytes = [2, 7, 9];
                string own = $"courses/{copy:N}/lessons/{Guid.NewGuid():N}/video.mp4";
                string shared = $"courses/{copy:N}/lessons/{Guid.NewGuid():N}/video.mp4";
                foreach (string path in new[] { own, shared, "home.mp4" })
                {
                    string disk = Path.Join(media.FullName, path);
                    Directory.CreateDirectory(Path.GetDirectoryName(disk)!);
                    await File.WriteAllBytesAsync(disk, bytes);
                }
                async Task<Guid> AddLesson(Guid course, string file)
                {
                    using HttpResponseMessage lesson = await SendAsync(browser, auth, HttpMethod.Post, "/api/library/lessons",
                        new { categoryId = course, title = "Lesson", videoPath = file });
                    return await ResultIdAsync(lesson);
                }

                await AddLesson(copy, own);
                await AddLesson(copy, shared);
                await AddLesson(copy, "home.mp4");
                Guid kept = await AddLesson(original, shared);
                string keptUrl = $"/api/library/lessons/{kept}";
                PlaybackDto playback = (await browser.GetFromJsonAsync<PlaybackDto>(keptUrl + "/playback"))!;
                using HttpResponseMessage watch = await SendAsync(browser, auth, HttpMethod.Put, keptUrl + "/playback",
                    new { playback.VideoKey, positionMs = 1000, durationMs = 10000, watched = new[] { 0, 1000 } });
                watch.EnsureSuccessStatusCode();

                IScheduler scheduler = await host.Services.GetRequiredService<ISchedulerFactory>().GetScheduler();
                await scheduler.Standby();
                string protectedFile = Path.Join(media.FullName, own);
                using (FileStream busy = new(protectedFile, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    using HttpResponseMessage remove = await SendAsync(browser, auth, HttpMethod.Delete, $"{shelf}/{copy}?includeLessons=true");
                    Assert.That(remove.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                    Assert.That(File.Exists(protectedFile), Is.True);
                    using IServiceScope scope = host.Services.CreateScope();
                    Assert.That(await scope.ServiceProvider.GetRequiredService<LectoryDbContext>().MediaRemovals.AnyAsync(), Is.True);
                }

                await using WebApplicationFactory<Program> restarted = host.ReplaceContainer();
                using HttpClient newBrowser = host.CreateBrowser(restarted);
                using HttpResponseMessage healthy = await newBrowser.GetAsync("/health");
                healthy.EnsureSuccessStatusCode();
                for (int i = 0; i < 160 && File.Exists(protectedFile); i++) { await Task.Delay(250); }
                Assert.That(File.Exists(protectedFile), Is.False);
                Assert.That((await browser.GetFromJsonAsync<CourseDto[]>(shelf))!.Single().Id, Is.EqualTo(original));
                Assert.That(await browser.GetByteArrayAsync(keptUrl + "/video"), Is.EqualTo(bytes));
                Assert.That((await browser.GetFromJsonAsync<PlaybackDto>(keptUrl + "/playback"))!.Percent, Is.EqualTo(10));
                Assert.That(await File.ReadAllBytesAsync(Path.Join(media.FullName, "home.mp4")), Is.EqualTo(bytes));

                using HttpResponseMessage last = await SendAsync(browser, auth, HttpMethod.Delete, keptUrl);
                Assert.That(last.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(File.Exists(Path.Join(media.FullName, shared)), Is.False);
            }
            finally
            {
                media.Delete(recursive: true);
            }
        }
    }
}
