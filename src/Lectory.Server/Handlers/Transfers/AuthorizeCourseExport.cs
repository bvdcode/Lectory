// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services.Transfers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using System.Data;
using System.Net;

namespace Lectory.Server.Handlers.Transfers
{
    internal record AuthorizeCourseExport(string Token, string Receiver, ExportAction Action) : IRequest<ExportAuthorization>;

    internal class AuthorizeCourseExportHandler(LectoryDbContext db, TransferTickets tickets, ILogger<AuthorizeCourseExportHandler> logger)
        : IRequestHandler<AuthorizeCourseExport, ExportAuthorization>
    {
        public async Task<ExportAuthorization> Handle(AuthorizeCourseExport request, CancellationToken ct)
        {
            if (request.Token.Length is 0 or > 512 || (request.Action != ExportAction.Preview
                && (request.Receiver.Length != 64 || !request.Receiver.All(char.IsAsciiHexDigit))))
            {
                return new();
            }

            string hash = TransferTickets.Fingerprint(request.Token);
            string owner = TransferTickets.Fingerprint(request.Receiver);
            IQueryable<CourseExportClaim> matching = db.CourseExportClaims.AsNoTracking().Where(item => item.LinkHash == hash);
            if (request.Action is ExportAction.Complete or ExportAction.Release)
            {
                return await ChangeClaimAsync(matching, owner, request.Action, ct);
            }

            CourseExportClaim? claim = await matching.SingleOrDefaultAsync(ct);
            if (claim is null)
            {
                if (request.Action == ExportAction.Preview)
                {
                    return new(tickets.ReadShare(request.Token));
                }

                if (request.Action != ExportAction.Claim || tickets.ReadShare(request.Token) is not Guid course)
                {
                    return new();
                }

                CourseExportClaim proposed = new() { CourseId = course, LinkHash = hash, ReceiverHash = owner };
                db.CourseExportClaims.Add(proposed);
                try
                {
                    await db.SaveChangesAsync(ct);
                    db.Entry(proposed).State = EntityState.Detached;
                    return new(course);
                }
                catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                    { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation })
                {
                    logger.LogDebug(exception, "Course export claim changed concurrently");
                    db.Entry(proposed).State = EntityState.Detached;
                    claim = await matching.SingleOrDefaultAsync(ct);
                }
            }

            if (claim is null || claim.ClosedAt is not null)
            {
                return new();
            }
            if (claim.ReceiverHash != owner)
            {
                return new(Denial: HttpStatusCode.Locked);
            }

            return new(claim.CourseId);
        }

        private async Task<ExportAuthorization> ChangeClaimAsync(IQueryable<CourseExportClaim> matching, string owner,
            ExportAction action, CancellationToken ct)
        {
            await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
            CourseExportClaim? claim = await matching.SingleOrDefaultAsync(ct);
            if (claim is null)
            {
                return new();
            }
            if (claim.ReceiverHash != owner)
            {
                return claim.ClosedAt is null ? new(Denial: HttpStatusCode.Locked) : new();
            }
            if (claim.ClosedAt is not null)
            {
                return new(claim.CourseId);
            }
            if (action == ExportAction.Release)
            {
                db.CourseExportClaims.Remove(claim);
            }
            else
            {
                db.CourseExportClaims.Attach(claim);
                claim.ClosedAt = DateTime.UtcNow;
            }
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            db.Entry(claim).State = EntityState.Detached;
            return new(claim.CourseId);
        }
    }
}
