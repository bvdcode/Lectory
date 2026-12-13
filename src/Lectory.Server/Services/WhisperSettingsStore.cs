// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Services
{
    internal class WhisperSettingsStore(LectoryDbContext db)
    {
        private static readonly SemaphoreSlim WriteLock = new(1);

        public async Task<WhisperSettings> ReadAsync(CancellationToken ct) =>
            await db.WhisperConfigurations.AsNoTracking().Where(setting => setting.Id == WhisperConfiguration.InstanceId)
                .Select(setting => new WhisperSettings(setting.Url, setting.Model, setting.Prompt, setting.BatchSize))
                .SingleOrDefaultAsync(ct) ?? WhisperSettings.Disabled;

        public async Task WriteAsync(WhisperSettings settings, CancellationToken ct)
        {
            await WriteLock.WaitAsync(ct);
            try
            {
                WhisperConfiguration? entry = await db.WhisperConfigurations.FindAsync([WhisperConfiguration.InstanceId], ct);
                if (entry is null)
                {
                    entry = new WhisperConfiguration(WhisperConfiguration.InstanceId);
                    db.WhisperConfigurations.Add(entry);
                }

                entry.Url = settings.Url;
                entry.Model = settings.Model;
                entry.Prompt = settings.Prompt;
                entry.BatchSize = settings.BatchSize;
                await db.SaveChangesAsync(ct);
            }
            finally
            {
                WriteLock.Release();
            }
        }
    }
}
