// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Quiz
{
    public record QuizDocument(string Title, QuizQuestion[] Questions);
}
