// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Cryptography;

namespace Lectory.Server.Notifications
{
    internal class PushKeyStore(LectoryDbContext db, IDataProtectionProvider protection, ILogger<PushKeyStore> logger)
    {
        private readonly IDataProtector _protector = protection.CreateProtector("Lectory.WebPush.Vapid");

        public string ReadPrivateKey(PushSigningKey key) => _protector.Unprotect(key.ProtectedPrivateKey);

        public async Task<PushSigningKey> GetAsync(CancellationToken ct)
        {
            PushSigningKey? stored = await db.PushSigningKeys.AsNoTracking().SingleOrDefaultAsync(ct);
            if (stored is not null)
            {
                return stored;
            }
            using ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            ECParameters key = signer.ExportParameters(true);
            string publicKey = WebEncoders.Base64UrlEncode([4, .. key.Q.X!, .. key.Q.Y!]);
            PushSigningKey generated = new(publicKey, _protector.Protect(WebEncoders.Base64UrlEncode(key.D!)));
            db.PushSigningKeys.Add(generated);
            try
            {
                await db.SaveChangesAsync(ct);
                return generated;
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                logger.LogDebug("Another instance initialized the Web Push signing key");
                db.Entry(generated).State = EntityState.Detached;
                return await db.PushSigningKeys.AsNoTracking().SingleAsync(ct);
            }
        }
    }
}
