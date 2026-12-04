// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Lectory.Server.Hubs
{
    [Authorize]
    public class StudyHub : Hub
    {
    }
}
