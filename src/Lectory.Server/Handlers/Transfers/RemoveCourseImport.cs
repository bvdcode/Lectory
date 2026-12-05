// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services.Transfers;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Transfers
{
    internal record RemoveCourseImport(Guid Id) : IRequest<LibraryWriteStatus>;

    internal class RemoveCourseImportHandler(TransferJobStore store, LectoryDbContext db)
        : IRequestHandler<RemoveCourseImport, LibraryWriteStatus>
    {
        public async Task<LibraryWriteStatus> Handle(RemoveCourseImport request, CancellationToken ct)
        {
            TransferProgress? progress = await store.ReadProgressAsync(request.Id, ct);
            if (progress is null)
            {
                return LibraryWriteStatus.Missing;
            }
            if (progress.Phase is TransferPhase.Removing or TransferPhase.Removed)
            {
                return LibraryWriteStatus.Saved;
            }
            if (progress.Phase == TransferPhase.Complete || await db.Courses.AnyAsync(course => course.Id == request.Id, ct))
            {
                return LibraryWriteStatus.Changed;
            }

            store.RequestRemoval(request.Id);
            return LibraryWriteStatus.Saved;
        }
    }
}
