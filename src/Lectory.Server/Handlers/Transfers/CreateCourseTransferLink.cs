// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Services.Transfers;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Transfers
{
    internal record CreateCourseTransferLink(Guid CourseId, Uri Origin) : IRequest<Uri?>;

    internal class CreateCourseTransferLinkHandler(LectoryDbContext db, TransferTickets tickets)
        : IRequestHandler<CreateCourseTransferLink, Uri?>
    {
        public async Task<Uri?> Handle(CreateCourseTransferLink request, CancellationToken ct)
        {
            if (!await db.Courses.AnyAsync(course => course.Id == request.CourseId, ct))
            {
                return null;
            }

            return new UriBuilder(request.Origin) { Path = "/library", Fragment = "import=" + tickets.Share(request.CourseId) }.Uri;
        }
    }
}
