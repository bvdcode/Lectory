// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLessonTimelineFrame(Guid Id, int Index, string? Revision) : IRequest<string?>;

    internal class ReadLessonTimelineFrameHandler(IMediator mediator, LessonPreviews previews)
        : IRequestHandler<ReadLessonTimelineFrame, string?>
    {
        public async Task<string?> Handle(ReadLessonTimelineFrame request, CancellationToken ct)
        {
            LessonTimeline? timeline = await mediator.Send(new ReadLessonTimeline(request.Id), ct);
            if (timeline is null || timeline.Revision != request.Revision || request.Index < 0 || request.Index >= timeline.Count)
            {
                return null;
            }

            return await previews.PrepareTimelineFrameAsync(timeline, request.Index, ct);
        }
    }
}
