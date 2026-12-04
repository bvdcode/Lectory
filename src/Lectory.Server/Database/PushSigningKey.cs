// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.EntityFrameworkCore.Abstractions;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lectory.Server.Database
{
    [Table("push_signing_keys")]
    public class PushSigningKey : BaseEntity<int>
    {
        public PushSigningKey() { }

        internal PushSigningKey(string publicKey, string protectedPrivateKey)
        {
            Id = 1;
            PublicKey = publicKey;
            ProtectedPrivateKey = protectedPrivateKey;
        }

        [Column("public_key")]
        public string PublicKey { get; set; } = null!;

        [Column("protected_private_key")]
        public string ProtectedPrivateKey { get; set; } = null!;
    }
}
