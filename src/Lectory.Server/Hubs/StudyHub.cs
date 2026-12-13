// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Lectory.Server.Auth;

namespace Lectory.Server.Hubs
{
    [Authorize]
    public class StudyHub : Hub
    {
        internal const string Administrators = "administrators";

        public override async Task OnConnectedAsync()
        {
            if (Context.User?.IsInRole(Session.AdminRole) == true)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, Administrators, Context.ConnectionAborted);
            }
            await base.OnConnectedAsync();
        }
    }
}
