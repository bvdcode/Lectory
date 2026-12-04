// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Microsoft.AspNetCore.WebUtilities;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

namespace Lectory.Server.Models.Requests
{
    public record PushSubscriptionInput([MaxLength(2048)] string Endpoint, [MaxLength(87)] string PublicKey,
        [MaxLength(22)] string AuthSecret)
    {
        public bool IsValid()
        {
            if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps
                || !uri.IsDefaultPort || uri.UserInfo.Length != 0 || uri.Fragment.Length != 0 || uri.AbsolutePath == "/")
            {
                return false;
            }
            string host = uri.IdnHost;
            if (host != "fcm.googleapis.com" && host != "updates.push.services.mozilla.com"
                && host != "web.push.apple.com" && !host.EndsWith(".push.apple.com", StringComparison.Ordinal)
                && !host.EndsWith(".notify.windows.com", StringComparison.Ordinal))
            {
                return false;
            }
            try
            {
                byte[] point = WebEncoders.Base64UrlDecode(PublicKey);
                if (point.Length != 65 || point[0] != 4 || WebEncoders.Base64UrlDecode(AuthSecret).Length != 16)
                {
                    return false;
                }
                using ECDiffieHellman deviceKey = ECDiffieHellman.Create(new ECParameters
                {
                    Curve = ECCurve.NamedCurves.nistP256,
                    Q = new ECPoint { X = point[1..33], Y = point[33..65] },
                });
                return true;
            }
            catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
            {
                return false;
            }
        }
    }
}
