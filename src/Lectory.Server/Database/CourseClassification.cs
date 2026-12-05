// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Database
{
    internal static class CourseClassification
    {
        public const int LabelLimit = 80;
        public const int TagLimit = 24;

        public static bool IsValid(string? category, string[]? tags)
            => (category is null || ValidLabel(category))
                && (tags is null || (tags.Length <= TagLimit && tags.All(ValidLabel)));

        public static void Apply(Course course, string? category, string[]? tags)
        {
            course.Category = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
            course.Tags = tags?.Select(tag => tag.Trim()).Where(tag => tag.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        private static bool ValidLabel(string? label)
            => label is not null && label.Length <= LabelLimit && !label.Any(char.IsControl);
    }
}
