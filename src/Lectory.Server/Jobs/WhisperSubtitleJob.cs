// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Quartz.Attributes;
using Lectory.Server.Handlers.Library;
using Quartz;

namespace Lectory.Server.Jobs
{
    [JobTrigger(hours: 1)]
    public class WhisperSubtitleJob(IMediator mediator) : IJob
    {
        public Task Execute(IJobExecutionContext context) => mediator.Send(new GenerateWhisperSubtitles(), context.CancellationToken);
    }
}
