// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models
{
    internal static class UserPreferences
    {
        private const string SensitiveCoursePrefix = "sensitive-course-";

        public static bool TryReadSensitiveCourse(string key, out Guid id)
        {
            id = Guid.Empty;
            return key.StartsWith(SensitiveCoursePrefix, StringComparison.Ordinal)
                && Guid.TryParseExact(key.AsSpan(SensitiveCoursePrefix.Length), "D", out id)
                && key == $"{SensitiveCoursePrefix}{id:D}";
        }

        public static bool IsValid(string key, string value)
        {
            return key switch
            {
                "timeZone" => value.Length <= 128 && (value == "UTC"
                    || TimeZoneInfo.TryFindSystemTimeZoneById(value, out TimeZoneInfo? zone) && zone.HasIanaId),
                "language" => value is "auto" or "en" or "ru" or "es" or "fr" or "pt"
                    or "id" or "zh-Hans" or "hi" or "bn" or "ar" or "ur",
                "playbackMuted" => value is "true" or "false",
                _ => value == "true" && TryReadSensitiveCourse(key, out _),
            };
        }
    }
}
