// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Microsoft.EntityFrameworkCore;
using Lectory.Server.Models;
using Lectory.Server.Models.Dto;

namespace Lectory.Server.Handlers.Auth
{
    internal record ReadAccountActivity(Guid UserId, Guid? CurrentSessionId) : IRequest<AccountActivity>;

    internal class ReadAccountActivityHandler(LectoryDbContext db) : IRequestHandler<ReadAccountActivity, AccountActivity>
    {
        public async Task<AccountActivity> Handle(ReadAccountActivity request, CancellationToken ct)
        {
            DateTime now = DateTime.UtcNow;
            IQueryable<AccountSession> owned = db.AccountSessions.AsNoTracking().Where(item => item.UserId == request.UserId);
            List<AccountSession> active = await owned.Where(item => item.EndedAt == null && item.ExpiresAt > now)
                .OrderByDescending(item => item.Id == request.CurrentSessionId).ThenByDescending(item => item.CreatedAt)
                .ToListAsync(ct);
            List<AccountSession> history = await owned.OrderByDescending(item => item.CreatedAt).Take(50).ToListAsync(ct);
            return new AccountActivity([.. active.Select(ToDto)], [.. history.Select(ToDto)]);

            AccountSessionDto ToDto(AccountSession item) => new()
            {
                Id = item.Id,
                SignedInAt = item.CreatedAt,
                Method = item.Method,
                IpAddress = item.IpAddress?.ToString(),
                UserAgent = item.UserAgent,
                IsCurrent = item.Id == request.CurrentSessionId,
            };
        }
    }
}
