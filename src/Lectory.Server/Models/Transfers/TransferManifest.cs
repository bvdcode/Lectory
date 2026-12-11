// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Text.Json.Serialization;

namespace Lectory.Server.Models.Transfers
{
    internal record TransferManifest(int Version, string Title, string? Description, string? Author,
        TransferAsset? Cover, TransferBlock[] Blocks, TransferLesson[] Lessons, string? Category = null, string[]? Tags = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool HasSensitiveContent = false)
    {
        internal const int FormatVersion = 1;

        public IEnumerable<TransferAsset> Assets() => Items().Select(item => item.Asset);

        public IEnumerable<(TransferAsset Asset, string Name)> Items()
        {
            if (Cover is not null)
            {
                yield return (Cover, Cover.Name);
            }

            foreach (TransferLesson lesson in Lessons)
            {
                if (lesson.Content is not null)
                {
                    yield return (lesson.Content, lesson.Title);
                }
                if (lesson.Cover is not null)
                {
                    yield return (lesson.Cover, lesson.Cover.Name);
                }
                foreach (TransferAsset attachment in lesson.Attachments)
                {
                    yield return (attachment, attachment.Name);
                }
            }
        }
    }
}
