// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models
{
    internal record UploadPosition(int Status, long Offset = 0, VideoFileStatus? Rejection = null);
}
