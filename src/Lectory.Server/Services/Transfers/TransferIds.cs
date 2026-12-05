// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Lectory.Server.Services.Transfers
{
    internal static class TransferIds
    {
        public static Guid Ordered(Guid importId, int index, bool block = false)
        {
            Span<byte> buffer = stackalloc byte[21];
            importId.TryWriteBytes(buffer);
            BinaryPrimitives.WriteInt32BigEndian(buffer[16..], index);
            buffer[20] = block ? (byte)1 : (byte)2;
            Span<byte> digest = stackalloc byte[32];
            SHA256.HashData(buffer, digest);
            BinaryPrimitives.WriteInt32BigEndian(digest, index);
            return new Guid(digest[..16], bigEndian: true);
        }

        public static Guid Attachment(Guid importId, Guid sourceId)
        {
            Span<byte> buffer = stackalloc byte[32];
            importId.TryWriteBytes(buffer);
            sourceId.TryWriteBytes(buffer[16..]);
            Span<byte> digest = stackalloc byte[32];
            SHA256.HashData(buffer, digest);
            return new Guid(digest[..16]);
        }
    }
}
