// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Text.Json.Serialization;

namespace Lectory.Server.Models.Transfers
{
    internal record TransferLesson(Guid Id, Guid? BlockId, string Title, string? Description, TransferAsset? Content,
        TransferAsset[] Attachments, TransferSubtitle[] Subtitles,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool HasSensitiveContent = false,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TransferAsset? Cover = null);
}
