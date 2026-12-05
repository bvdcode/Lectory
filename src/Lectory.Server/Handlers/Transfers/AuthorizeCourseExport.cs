// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services.Transfers;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lectory.Server.Handlers.Transfers
{
    internal record AuthorizeCourseExport(string Token, string Receiver, ExportAction Action) : IRequest<Guid?>;

    internal class AuthorizeCourseExportHandler(LectoryDbContext db, TransferTickets tickets, ILogger<AuthorizeCourseExportHandler> logger)
        : IRequestHandler<AuthorizeCourseExport, Guid?>
    {
        public async Task<Guid?> Handle(AuthorizeCourseExport request, CancellationToken ct)
        {
            if (request.Token.Length is 0 or > 512 || (request.Action != ExportAction.Preview
                && (request.Receiver.Length != 64 || !request.Receiver.All(char.IsAsciiHexDigit))))
            {
                return null;
            }

            string hash = TransferTickets.Fingerprint(request.Token);
            string owner = TransferTickets.Fingerprint(request.Receiver);
            IQueryable<CourseExportClaim> matching = db.CourseExportClaims.AsNoTracking().Where(item => item.LinkHash == hash);
            CourseExportClaim? claim = await matching.SingleOrDefaultAsync(ct);
            if (claim is null)
            {
                if (request.Action == ExportAction.Preview)
                {
                    return tickets.ReadShare(request.Token);
                }

                if (request.Action != ExportAction.Claim || tickets.ReadShare(request.Token) is not Guid course)
                {
                    return null;
                }

                CourseExportClaim proposed = new() { CourseId = course, LinkHash = hash, ReceiverHash = owner };
                db.CourseExportClaims.Add(proposed);
                try
                {
                    await db.SaveChangesAsync(ct);
                    db.Entry(proposed).State = EntityState.Detached;
                    return course;
                }
                catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                    { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation })
                {
                    logger.LogDebug(exception, "Course export claim changed concurrently");
                    db.Entry(proposed).State = EntityState.Detached;
                    claim = await matching.SingleOrDefaultAsync(ct);
                }
            }

            if (claim is null || claim.ReceiverHash != owner)
            {
                return null;
            }
            if (request.Action == ExportAction.Complete)
            {
                if (claim.ClosedAt is null)
                {
                    db.Attach(claim);
                    claim.ClosedAt = DateTime.UtcNow;
                    await db.SaveChangesAsync(ct);
                    db.Entry(claim).State = EntityState.Detached;
                }

                return claim.CourseId;
            }

            return claim.ClosedAt is null ? claim.CourseId : null;
        }
    }
}
