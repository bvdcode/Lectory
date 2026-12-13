// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models
{
    internal record LessonMediaReadResult(LessonMediaReadStatus Status, MediaFile? File = null);
}
