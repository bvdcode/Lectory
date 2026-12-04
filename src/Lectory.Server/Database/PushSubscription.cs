// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.EntityFrameworkCore.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lectory.Server.Database
{
    [Table("push_subscriptions")]
    [Index(nameof(Endpoint), IsUnique = true)]
    public class PushSubscription : BaseEntity<Guid>
    {
        public PushSubscription() { }

        internal PushSubscription(Guid id) => Id = id;

        [Column("user_id")]
        public Guid UserId { get; set; }

        [ForeignKey(nameof(UserId)), DeleteBehavior(DeleteBehavior.Restrict)]
        public User User { get; set; } = null!;

        [MaxLength(2048)]
        [Column("endpoint")]
        public string Endpoint { get; set; } = null!;

        [Column("public_key")]
        public string PublicKey { get; set; } = null!;

        [Column("auth_secret")]
        public string AuthSecret { get; set; } = null!;
    }
}
