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
        private static async Task VerifyLargeAttachmentPreviewAsync(HttpClient importer, JsonElement receiver, string link,
            string sourceAttachment)
        {
            const long oversized = 1024L * 1024L * 1024L + 1;
            await using FileStream file = new(sourceAttachment, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
            long original = file.Length;
            file.SetLength(oversized);
            try
            {
                using HttpResponseMessage preview = await SendAsync(importer, receiver, HttpMethod.Post,
                    "/api/library/transfers/preview", link);
                preview.EnsureSuccessStatusCode();
                TransferPreview summary = (await preview.Content.ReadFromJsonAsync<TransferPreview>())!;
                Assert.That(summary.TotalBytes, Is.GreaterThan(oversized));
            }
            finally
            {
                file.SetLength(original);
            }
        }

        private static async Task VerifyCoverRetryAsync(HttpClient importer, JsonElement receiver, string url,
            string folder, int expectedLength, Action<int> setFault)
        {
            foreach ((int mode, TransferFailureKind failure) in new[]
            {
                (WrongCoverRevision, TransferFailureKind.InvalidRevision),
                (OversizedChunkedCover, TransferFailureKind.InvalidLength),
                (OversizedDeclaredCover, TransferFailureKind.InvalidLength),
            })
            {
                setFault(mode);
                using HttpResponseMessage retry = await SendAsync(importer, receiver, HttpMethod.Post, url + "/retry");
                Assert.That(retry.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
                TransferProgress failed = await WaitForCourseTransferAsync(importer, url);
                Assert.That(failed.Failure?.Kind, Is.EqualTo(failure));
                Assert.That(failed.CurrentItem, Is.EqualTo("cover.avif"));
                string part = Directory.GetFiles(folder, "Cover-*.part").Single();
                Assert.That(new FileInfo(part).Length, Is.LessThan(expectedLength));
            }

            setFault(0);
            using HttpResponseMessage corrected = await SendAsync(importer, receiver, HttpMethod.Post, url + "/retry");
            Assert.That(corrected.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That((await WaitForCourseTransferAsync(importer, url)).Phase, Is.EqualTo(TransferPhase.Complete));
        }

        private static async Task VerifyImportLinkReleasedAsync(HttpClient importer, JsonElement receiver, string link,
            string oldTicket, string folder)
        {
            const string transfers = "/api/library/transfers";
            string receipt = Path.Join(folder, "ack-attempt");
            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(25));
            while (!File.Exists(receipt))
            {
                await Task.Delay(100, timeout.Token);
            }

            using HttpResponseMessage locked = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/preview", link);
            Assert.That(locked.StatusCode, Is.EqualTo(HttpStatusCode.Locked));
            Assert.That(File.Exists(Path.Join(folder, "job.json")), Is.True);
            File.SetLastWriteTimeUtc(receipt, DateTime.UtcNow.AddMinutes(-2));
            while (File.Exists(Path.Join(folder, "job.json")))
            {
                await Task.Delay(100, timeout.Token);
            }

            using HttpResponseMessage stale = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/imports", oldTicket);
            Assert.That(stale.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            using HttpResponseMessage preview = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/preview", link);
            preview.EnsureSuccessStatusCode();
            TransferPreview restored = (await preview.Content.ReadFromJsonAsync<TransferPreview>())!;
            using HttpResponseMessage queued = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/imports", restored.Confirmation);
            Guid import = await ResultIdAsync(queued);
            Assert.That((await WaitForCourseTransferAsync(importer, $"{transfers}/imports/{import}")).Phase, Is.EqualTo(TransferPhase.Complete));
            while (true)
            {
                using HttpResponseMessage closed = await SendAsync(importer, receiver, HttpMethod.Post, transfers + "/preview", link);
                if (closed.StatusCode != HttpStatusCode.Locked)
                {
                    Assert.That(closed.StatusCode, Is.EqualTo(HttpStatusCode.Gone));
                    break;
                }
                await Task.Delay(100, timeout.Token);
            }
        }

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

        private static async Task<TransferProgress> WaitForCourseTransferAsync(HttpClient browser, string url)
        {
            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(35));
            while (true)
            {
                TransferProgress progress = (await browser.GetFromJsonAsync<TransferProgress>(url, timeout.Token))!;
                if (progress.Phase != TransferPhase.Copying)
                {
                    return progress;
                }

                await Task.Delay(200, timeout.Token);
            }
        }
    }
}
