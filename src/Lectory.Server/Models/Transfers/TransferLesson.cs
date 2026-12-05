// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Transfers
{
    internal record TransferLesson(Guid Id, Guid? BlockId, string Title, string? Description, TransferAsset Content,
        TransferAsset[] Attachments, TransferSubtitle[] Subtitles);
}
