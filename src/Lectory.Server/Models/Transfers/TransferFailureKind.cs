// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Text.Json.Serialization;

namespace Lectory.Server.Models.Transfers
{
    [JsonConverter(typeof(JsonStringEnumConverter<TransferFailureKind>))]
    public enum TransferFailureKind
    {
        Dns,
        Connection,
        Timeout,
        SourceUnavailable,
        SourceReserved,
        SourceChanged,
        SourceHttp,
        InvalidResponse,
        InvalidRange,
        InvalidLength,
        InvalidRevision,
        EncodedResponse,
        Interrupted,
        InvalidMedia,
        Storage,
        Database,
        InvalidLink,
    }
}
