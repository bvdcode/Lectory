// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel.DataAnnotations;

namespace Lectory.Server.Models.Requests
{
    public record LessonNoteInput([Required, StringLength(4000)] string Text, long AtMs, Guid? Revision);
}
