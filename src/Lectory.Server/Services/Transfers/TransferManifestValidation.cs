// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using Lectory.Server.Models.Requests;
using Lectory.Server.Models.Transfers;
using System.Globalization;

namespace Lectory.Server.Services.Transfers
{
    internal static class TransferManifestValidation
    {
        public static long Validate(TransferManifest manifest)
        {
            if (manifest.Version != TransferManifest.FormatVersion || !Text(manifest.Title, 120)
                || !OptionalText(manifest.Description, 2000) || !OptionalText(manifest.Author, CourseAuthor.NameLimit)
                || !CourseClassification.IsValid(manifest.Category, manifest.Tags)
                || manifest.Blocks is null || manifest.Lessons is null)
            {
                throw new InvalidDataException("Unsupported course manifest.");
            }

            HashSet<Guid> blocks = [];
            foreach (TransferBlock block in manifest.Blocks)
            {
                if (block is null || !Text(block.Title, 120) || block.Id == Guid.Empty || !blocks.Add(block.Id))
                {
                    throw new InvalidDataException("Invalid course block.");
                }
            }

            HashSet<Guid> lessons = [];
            foreach (TransferLesson lesson in manifest.Lessons)
            {
                if (lesson is null || lesson.Id == Guid.Empty || !lessons.Add(lesson.Id) || !Text(lesson.Title, 120)
                    || !OptionalText(lesson.Description, int.MaxValue) || (lesson.BlockId is Guid block && !blocks.Contains(block))
                    || !ValidLessonContent(lesson)
                    || (lesson.Cover is { } cover && (cover.Id != lesson.Id || cover.Kind != TransferFileKind.LessonCover
                        || lesson.Content?.Kind != TransferFileKind.Video))
                    || lesson.Attachments is null || lesson.Attachments.Any(file => file?.Kind != TransferFileKind.Attachment)
                    || lesson.Subtitles is null || (lesson.Content?.Kind != TransferFileKind.Video && lesson.Subtitles.Length != 0))
                {
                    throw new InvalidDataException("Invalid imported lesson.");
                }

                foreach (TransferSubtitle track in lesson.Subtitles)
                {
                    if (track is null || !Text(track.Name, LessonSubtitleSegment.MaxNameLength)
                        || !Text(track.Language, LessonSubtitleSegment.MaxLanguageLength)
                        || track.Language.Any(letter => !char.IsAsciiLetterOrDigit(letter) && letter != '-')
                        || CultureInfo.GetCultureInfo(track.Language).Name.Length == 0 || track.Cues is not { Length: > 0 }
                        || track.Cues.Any(cue => !ValidCue(cue)))
                    {
                        throw new InvalidDataException("Invalid imported subtitle track.");
                    }
                }
            }

            if (manifest.Cover is { Kind: not TransferFileKind.Cover })
            {
                throw new InvalidDataException("Invalid course cover.");
            }

            long total = 0;
            HashSet<(TransferFileKind, Guid)> assets = [];
            foreach (TransferAsset asset in manifest.Assets())
            {
                if (!ValidAsset(asset) || !assets.Add((asset.Kind, asset.Id)) || asset.Size > long.MaxValue - total)
                {
                    throw new InvalidDataException("Invalid course file.");
                }

                total += asset.Size;
            }

            return total;
        }

        private static bool ValidLessonContent(TransferLesson lesson)
            => lesson.Content is { } content
                ? content.Id == lesson.Id && content.Kind is TransferFileKind.Video or TransferFileKind.Quiz
                : !string.IsNullOrWhiteSpace(lesson.Description);

        private static bool ValidAsset(TransferAsset asset)
        {
            if (asset.Id == Guid.Empty || !Text(asset.Name, LessonAttachment.MaxNameLength) || asset.Name is "." or ".."
                || asset.Name.IndexOfAny(['/', '\\', ':']) >= 0 || asset.Name.Any(char.IsControl)
                || asset.Size <= 0 || asset.Revision is not { Length: 64 } || !asset.Revision.All(char.IsAsciiHexDigit))
            {
                return false;
            }

            string extension = Path.GetExtension(asset.Name);
            return asset.Kind switch
            {
                TransferFileKind.Cover => asset.Size <= CourseInput.MaximumCoverBytes && extension is ".jpg" or ".png" or ".webp" or ".avif",
                TransferFileKind.LessonCover => asset.Size <= CourseInput.MaximumCoverBytes && asset.Name == "lesson-cover",
                TransferFileKind.Video => extension is ".mp4" or ".m4v" or ".webm" or ".ogv" or ".m4a",
                TransferFileKind.Quiz => asset.Size <= QuizPackages.MaxPackageBytes && extension == ".zip",
                TransferFileKind.Attachment => true,
                _ => false,
            };
        }

        private static bool ValidCue(SubtitleCue? cue) => cue is not null && cue.StartMs >= 0
            && cue.EndMs > cue.StartMs && Text(cue.Text, SubtitleFiles.MaxFileBytes)
            && cue.Text.Split('\n').All(line => !string.IsNullOrWhiteSpace(line)) && !cue.Text.Contains('\r');

        private static bool OptionalText(string? value, int limit) => value is null || (value.Length <= limit && !value.Contains('\0'));

        private static bool Text(string? value, int limit) => !string.IsNullOrWhiteSpace(value) && OptionalText(value, limit);
    }
}
