// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Models.Transfers
{
    internal class TransferSourceException(TransferFailureKind kind, string message) : Exception(message)
    {
        public TransferFailureKind Kind { get; } = kind;
    }
}
