// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Transfers;
using System.Net;
using System.Net.Sockets;

namespace Lectory.Server.Services.Transfers
{
    internal class TransferOriginPolicy(IConfiguration configuration)
    {
        private const string LinkPrefix = "#import=";

        private readonly HashSet<string> _trusted = (configuration["LECTORY_TRANSFER_TRUSTED_ORIGINS"] ?? "")
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(ParseOrigin).OfType<Uri>().Select(uri => uri.GetLeftPart(UriPartial.Authority))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        public TransferSource? ReadLink(string link)
        {
            if (!Uri.TryCreate(link, UriKind.Absolute, out Uri? uri)
                || uri.AbsolutePath != "/library" || uri.UserInfo.Length > 0 || uri.Query.Length > 0
                || !uri.Fragment.StartsWith(LinkPrefix, StringComparison.Ordinal)
                || !(IsTrusted(uri) || uri.Scheme == Uri.UriSchemeHttps))
            {
                return null;
            }

            string token = uri.Fragment[LinkPrefix.Length..];
            return token.Length is > 0 and <= 512
                && token.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_')
                ? new TransferSource(new Uri(uri.GetLeftPart(UriPartial.Authority)), token)
                : null;
        }

        public bool IsTrusted(Uri uri) => _trusted.Contains(uri.GetLeftPart(UriPartial.Authority));

        private static Uri? ParseOrigin(string value) =>
            Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
            && uri.Scheme is "http" or "https" && uri.AbsolutePath == "/"
            && uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0
            ? uri : null;

        public static bool IsPublic(IPAddress address)
        {
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }

            byte[] bytes = address.GetAddressBytes();
            if (address.AddressFamily == AddressFamily.InterNetwork)
            {
                return bytes[0] switch
                {
                    0 or 10 or 127 or >= 224 => false,
                    100 when bytes[1] is >= 64 and <= 127 => false,
                    169 when bytes[1] == 254 => false,
                    172 when bytes[1] is >= 16 and <= 31 => false,
                    192 when bytes[1] == 168 || (bytes[1] == 0 && bytes[2] is 0 or 2)
                        || (bytes[1] == 88 && bytes[2] == 99) => false,
                    198 when bytes[1] is 18 or 19 || (bytes[1] == 51 && bytes[2] == 100) => false,
                    203 when bytes[1] == 0 && bytes[2] == 113 => false,
                    _ => true,
                };
            }

            return (bytes[0] & 0xe0) == 0x20
                && !(bytes[0] == 0x20 && bytes[1] == 0x01 && (bytes[2] <= 1 || (bytes[2] == 0x0d && bytes[3] == 0xb8)))
                && !(bytes[0] == 0x20 && bytes[1] == 0x02)
                && !(bytes[0] == 0x3f && (bytes[1] & 0xf0) == 0xf0);
        }
    }
}
