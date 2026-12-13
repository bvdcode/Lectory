// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Dto;
using Lectory.Server.Services;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadLessonVideoInfo(Guid LessonId) : IRequest<LessonVideoInfoDto?>;

    internal class ReadLessonVideoInfoHandler(IMediator mediator, LessonPreviews previews)
        : IRequestHandler<ReadLessonVideoInfo, LessonVideoInfoDto?>
    {
        public async Task<LessonVideoInfoDto?> Handle(ReadLessonVideoInfo request, CancellationToken ct)
        {
            LessonMediaReadResult result = await mediator.Send(new ReadVideoFile(request.LessonId), ct);
            return result.File is MediaFile file ? await previews.ReadVideoInfoAsync(file, ct) : null;
        }
    }
}
