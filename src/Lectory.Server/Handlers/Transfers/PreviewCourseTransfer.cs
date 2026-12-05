// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models.Transfers;
using Lectory.Server.Services.Transfers;

namespace Lectory.Server.Handlers.Transfers
{
    internal record PreviewCourseTransfer(string Link) : IRequest<TransferPreview?>;

    internal class PreviewCourseTransferHandler(TransferOriginPolicy policy, CourseTransferClient peer, TransferTickets tickets)
        : IRequestHandler<PreviewCourseTransfer, TransferPreview?>
    {
        public async Task<TransferPreview?> Handle(PreviewCourseTransfer request, CancellationToken ct)
        {
            string link = request.Link.Trim();
            if (policy.ReadLink(link) is not TransferSource source)
            {
                return null;
            }

            source = await peer.ResolveAsync(source, ct);
            TransferSourceResponse remote = await peer.ReadAsync(source, ct);
            TransferManifest course = remote.Manifest;
            string ticket = tickets.Confirm(new(Guid.CreateVersion7(), link, remote.Revision));
            return new(course.Title, course.Description, course.Author, course.Lessons.Length, course.Blocks.Length,
                course.Assets().Sum(asset => asset.Size), ticket);
        }
    }
}
