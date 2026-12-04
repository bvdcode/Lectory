// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Quiz
{
    public record QuizQuestion(string Text, string? Image, QuizChoice[] Choices, int[] Correct);
}
