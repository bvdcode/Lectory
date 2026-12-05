// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;

namespace Lectory.Server.Models.Transfers
{
    public record TransferFailure(TransferFailureKind Kind, int? HttpStatus = null)
    {
        internal bool CanRetry => Kind is TransferFailureKind.Dns or TransferFailureKind.Connection or TransferFailureKind.Timeout
            or TransferFailureKind.SourceHttp or TransferFailureKind.SourceReserved or TransferFailureKind.InvalidResponse or TransferFailureKind.Interrupted
            or TransferFailureKind.InvalidRange or TransferFailureKind.InvalidLength or TransferFailureKind.InvalidRevision
            or TransferFailureKind.EncodedResponse
            or TransferFailureKind.Storage or TransferFailureKind.Database;

        internal static TransferFailure Describe(Exception exception) => exception switch
        {
            TransferSourceException source => new(source.Kind),
            HttpRequestException { StatusCode: HttpStatusCode.PreconditionFailed } => new(TransferFailureKind.SourceChanged, 412),
            HttpRequestException { StatusCode: HttpStatusCode.NotFound or HttpStatusCode.Gone } unavailable
                => new(TransferFailureKind.SourceUnavailable, (int?)unavailable.StatusCode),
            HttpRequestException { StatusCode: HttpStatusCode.Locked } => new(TransferFailureKind.SourceReserved, 423),
            HttpRequestException { StatusCode: not null } remote => new(TransferFailureKind.SourceHttp, (int?)remote.StatusCode),
            HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError } => new(TransferFailureKind.Dns),
            HttpRequestException { InnerException: HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError } }
                => new(TransferFailureKind.Dns),
            HttpRequestException { InnerException: SocketException { SocketErrorCode: SocketError.HostNotFound or SocketError.NoData or SocketError.TryAgain } }
                => new(TransferFailureKind.Dns),
            HttpRequestException => new(TransferFailureKind.Connection),
            OperationCanceledException => new(TransferFailureKind.Timeout),
            EndOfStreamException => new(TransferFailureKind.Interrupted),
            DbUpdateException => new(TransferFailureKind.Database),
            CryptographicException or JsonException => new(TransferFailureKind.InvalidLink),
            InvalidDataException => new(TransferFailureKind.InvalidMedia),
            IOException or UnauthorizedAccessException => new(TransferFailureKind.Storage),
            _ => new(TransferFailureKind.InvalidResponse),
        };
    }
}
