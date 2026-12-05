// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Transfers;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text;

namespace Lectory.Server.Services.Transfers
{
    public class TransferTickets(IDataProtectionProvider protection, ILogger<TransferTickets> logger)
    {
        private readonly ITimeLimitedDataProtector _share = protection
            .CreateProtector("course-transfer.export.v1").ToTimeLimitedDataProtector();

        private readonly ITimeLimitedDataProtector _confirmation = protection
            .CreateProtector("course-transfer.confirm.v1").ToTimeLimitedDataProtector();

        private readonly IDataProtector _queued = protection.CreateProtector("course-transfer.queue.v1");

        public string Share(Guid courseId) => _share.Protect(courseId.ToString("D"), TimeSpan.FromDays(7));

        public Guid? ReadShare(string token)
        {
            try
            {
                return Guid.TryParseExact(_share.Unprotect(token), "D", out Guid id) ? id : null;
            }
            catch (CryptographicException exception)
            {
                logger.LogDebug(exception, "Could not open course export ticket");
                return null;
            }
        }

        internal string Confirm(TransferConfirmation confirmation) =>
            _confirmation.Protect(JsonSerializer.Serialize(confirmation), TimeSpan.FromHours(1));

        internal TransferConfirmation? ReadConfirmation(string token)
        {
            try
            {
                return JsonSerializer.Deserialize<TransferConfirmation>(_confirmation.Unprotect(token));
            }
            catch (CryptographicException exception)
            {
                logger.LogDebug(exception, "Could not open course import ticket");
                return null;
            }
        }

        internal static string Fingerprint(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

        public string ProtectLink(string link) => _queued.Protect(link);

        public string OpenLink(string protectedLink) => _queued.Unprotect(protectedLink);
    }
}
