// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models
{
    internal static class UserPreferences
    {
        public static bool IsValid(string key, string value)
        {
            return key switch
            {
                "timeZone" => value.Length <= 128 && (value == "UTC"
                    || TimeZoneInfo.TryFindSystemTimeZoneById(value, out TimeZoneInfo? zone) && zone.HasIanaId),
                "language" => value is "auto" or "en" or "ru" or "es" or "fr" or "pt"
                    or "id" or "zh-Hans" or "hi" or "bn" or "ar" or "ur",
                _ => false,
            };
        }
    }
}
