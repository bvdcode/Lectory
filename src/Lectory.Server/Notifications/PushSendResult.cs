// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Notifications
{
    internal enum PushSendResult
    {
        Accepted,
        SubscriptionExpired,
        Unsent,
    }
}
