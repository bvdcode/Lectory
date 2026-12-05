// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Transfers;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lectory.Tests
{
    public partial class AccountTests
    {
        [Test]
        public async Task LegacyFailedImportCanBeRemovedWithoutTheOriginalJob()
        {
            DirectoryInfo media = Directory.CreateTempSubdirectory("lectory-legacy-import-");
            try
            {
                await using LectoryFactory factory = new(mediaRoot: media.FullName);
                using HttpClient admin = factory.CreateBrowser();
                using HttpResponseMessage setup = await SendAsync(admin, await SessionAsync(admin), HttpMethod.Post,
                    "/api/auth/setup", new { username = "admin", password = Password });
                setup.EnsureSuccessStatusCode();
                JsonElement session = await SessionAsync(admin);
                Guid id = Guid.NewGuid();
                DirectoryInfo folder = media.CreateSubdirectory(".course-imports").CreateSubdirectory(id.ToString("N"));
                string status = JsonSerializer.Serialize(new { phase = 2, copiedBytes = 3, totalBytes = 200, title = "Blender", currentItem = "cover.jpg" });
                await File.WriteAllTextAsync(Path.Join(folder.FullName, "progress.json"), status);
                await File.WriteAllBytesAsync(Path.Join(folder.FullName, "Cover-old.part"), [1, 2, 3]);
                const string imports = "/api/library/transfers/imports";
                string item = $"{imports}/{id}";
                ImportCard card = (await admin.GetFromJsonAsync<ImportCard[]>(imports))!.Single();
                Assert.That(card.Progress.Failure, Is.Null);
                Assert.That(card.Progress.CanRetry, Is.False);
                using HttpResponseMessage retry = await SendAsync(admin, session, HttpMethod.Post, item + "/retry");
                Assert.That(retry.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));

                using HttpResponseMessage remove = await SendAsync(admin, session, HttpMethod.Delete, item);
                Assert.That(remove.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
                using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(25));
                while (true)
                {
                    using HttpResponseMessage current = await admin.GetAsync(item, timeout.Token);
                    if (current.StatusCode == HttpStatusCode.NotFound)
                    {
                        break;
                    }
                    await Task.Delay(100, timeout.Token);
                }
                Assert.That(await admin.GetFromJsonAsync<ImportCard[]>(imports), Is.Empty);
                Assert.That(folder.GetFiles("*.part"), Is.Empty);
            }
            finally
            {
                media.Delete(recursive: true);
            }
        }
    }
}
