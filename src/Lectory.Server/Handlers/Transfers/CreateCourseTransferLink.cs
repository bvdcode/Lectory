// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Services.Transfers;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Transfers
{
    internal record CreateCourseTransferLink(Guid CourseId, Uri Origin) : IRequest<Uri?>;

    internal class CreateCourseTransferLinkHandler(LectoryDbContext db, TransferTickets tickets, ILogger<CreateCourseTransferLinkHandler> logger)
        : IRequestHandler<CreateCourseTransferLink, Uri?>
    {
        public async Task<Uri?> Handle(CreateCourseTransferLink request, CancellationToken ct)
        {
            if (!await db.Courses.AnyAsync(course => course.Id == request.CourseId, ct))
            {
                return null;
            }

            DateTime cutoff = DateTime.UtcNow.AddDays(-7);
            db.CourseExportClaims.RemoveRange(await db.CourseExportClaims.Where(item => item.ClosedAt < cutoff).Take(100).ToArrayAsync(ct));
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                logger.LogDebug(exception, "Expired export claims were removed concurrently");
            }

            return new UriBuilder(request.Origin) { Path = "/library", Fragment = "import=" + tickets.Share(request.CourseId) }.Uri;
        }
    }
}
