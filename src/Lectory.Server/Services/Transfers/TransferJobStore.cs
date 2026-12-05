// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Transfers;
using System.Text.Json;

namespace Lectory.Server.Services.Transfers
{
    internal class TransferJobStore(MediaLibrary media, ILogger<TransferJobStore> logger)
    {
        private const string Folder = ".course-imports";
        private const string StateFile = "job.json";
        private const string StatusFile = "progress.json";
        private const string RemovalFile = "remove";

        public IEnumerable<Guid> Jobs(bool pendingOnly)
        {
            string root = Path.Join(media.Root, Folder);
            if (!Directory.Exists(root))
            {
                yield break;
            }

            foreach (string path in Directory.EnumerateDirectories(root).Order(StringComparer.Ordinal))
            {
                if (Guid.TryParseExact(Path.GetFileName(path), "N", out Guid id) && (!pendingOnly
                    || File.Exists(Path.Join(path, StateFile)) || File.Exists(Path.Join(path, RemovalFile))))
                {
                    yield return id;
                }
            }
        }

        public async Task CreateAsync(Guid id, TransferJobState state, CancellationToken ct)
        {
            DirectoryInfo directory = CreateDirectory(id);
            string path = Path.Join(directory.FullName, StateFile);
            if (File.Exists(path) || File.Exists(Path.Join(directory.FullName, StatusFile)))
            {
                return;
            }

            try
            {
                await WriteAsync(path, state, overwrite: false, ct);
            }
            catch (IOException exception) when (File.Exists(path) || File.Exists(Path.Join(directory.FullName, StatusFile)))
            {
                logger.LogDebug(exception, "Course import {ImportId} is already queued", id);
            }
        }

        public async Task<TransferProgress?> ReadProgressAsync(Guid id, CancellationToken ct)
        {
            TransferProgress? recorded = await ReadAsync<TransferProgress>(id, StatusFile, ct);
            if (recorded is not null)
            {
                return RemovalRequested(id) && recorded.Phase is TransferPhase.Copying or TransferPhase.Failed
                    ? recorded with { Phase = TransferPhase.Removing, CanRetry = false }
                    : recorded;
            }

            TransferJobState? job = await ReadJobAsync(id, ct);
            if (job is null)
            {
                return await ReadAsync<TransferProgress>(id, StatusFile, ct);
            }

            TransferPhase phase = RemovalRequested(id) ? TransferPhase.Removing : TransferPhase.Copying;
            return new(phase, 0, job.Manifest.Assets().Sum(file => file.Size), null, job.Manifest.Title);
        }

        public Task<TransferJobState?> ReadJobAsync(Guid id, CancellationToken ct) => ReadAsync<TransferJobState>(id, StateFile, ct);

        public Task UpdateAsync(Guid id, TransferProgress progress, CancellationToken ct)
            => WriteAsync(Path.Join(CreateDirectory(id).FullName, StatusFile), progress, overwrite: true, ct);

        public FileStream? TryLease(Guid id)
        {
            string path = Path.Join(CreateDirectory(id).FullName, "lock");
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            }
            catch (IOException exception)
            {
                logger.LogDebug(exception, "Could not acquire course import {ImportId}", id);
                return null;
            }
        }

        public string DownloadPath(Guid id, TransferAsset file) =>
            Path.Join(CreateDirectory(id).FullName, $"{file.Kind}-{file.Id:N}.part");

        public bool ReceiptExpired(Guid id) =>
            File.GetLastWriteTimeUtc(Path.Join(CreateDirectory(id).FullName, StatusFile)) < DateTime.UtcNow.AddDays(-7);

        public bool AcknowledgementDue(Guid id)
        {
            string path = Path.Join(CreateDirectory(id).FullName, "ack-attempt");
            return !File.Exists(path) || File.GetLastWriteTimeUtc(path) <= DateTime.UtcNow.AddMinutes(-1);
        }

        public void RecordAcknowledgementAttempt(Guid id)
        {
            using FileStream marker = File.Create(Path.Join(CreateDirectory(id).FullName, "ack-attempt"));
        }

        public void ClearParts(Guid id)
        {
            DirectoryInfo directory = CreateDirectory(id);
            foreach (FileInfo file in directory.EnumerateFiles("*.part"))
            {
                file.Delete();
            }
        }

        public void ClearDownloads(Guid id)
        {
            ClearParts(id);
            File.Delete(Path.Join(CreateDirectory(id).FullName, StateFile));
        }

        public bool RemovalRequested(Guid id) => media.ResolveFile($"{Folder}/{id:N}/{RemovalFile}") is not null;

        public void RequestRemoval(Guid id)
        {
            using FileStream marker = new(Path.Join(CreateDirectory(id).FullName, RemovalFile),
                FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        }

        public void ClearRemoval(Guid id) => File.Delete(Path.Join(CreateDirectory(id).FullName, RemovalFile));

        public void PruneCompleted()
        {
            string root = Path.Join(media.Root, Folder);
            if (!Directory.Exists(root))
            {
                return;
            }

            foreach (DirectoryInfo directory in new DirectoryInfo(root).EnumerateDirectories())
            {
                if (!Guid.TryParseExact(directory.Name, "N", out _) || (directory.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    continue;
                }

                FileInfo status = new(Path.Join(directory.FullName, StatusFile));
                if (status.Exists && status.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-7)
                    && !File.Exists(Path.Join(directory.FullName, StateFile))
                    && !File.Exists(Path.Join(directory.FullName, RemovalFile)))
                {
                    directory.Delete(recursive: true);
                }
            }
        }

        private DirectoryInfo CreateDirectory(Guid id)
        {
            DirectoryInfo root = MediaLibrary.CreateStorageDirectory(Directory.CreateDirectory(media.Root), Folder);
            return MediaLibrary.CreateStorageDirectory(root, id.ToString("N"));
        }

        private async Task<T?> ReadAsync<T>(Guid id, string name, CancellationToken ct)
        {
            if (media.ResolveFile($"{Folder}/{id:N}/{name}") is not string path)
            {
                return default;
            }

            try
            {
                await using FileStream source = new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
                    bufferSize: 4096, useAsync: true);
                return await JsonSerializer.DeserializeAsync<T>(source, JsonSerializerOptions.Web, ct);
            }
            catch (FileNotFoundException exception)
            {
                logger.LogDebug(exception, "Course import {ImportId} changed during read", id);
                return default;
            }
        }

        private static async Task WriteAsync<T>(string path, T value, bool overwrite, CancellationToken ct)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await using (FileStream destination = new(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    bufferSize: 4096, useAsync: true))
                {
                    await JsonSerializer.SerializeAsync(destination, value, JsonSerializerOptions.Web, ct);
                }

                File.Move(temporary, path, overwrite);
            }
            finally
            {
                File.Delete(temporary);
            }
        }
    }
}
