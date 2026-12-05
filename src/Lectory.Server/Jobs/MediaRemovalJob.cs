// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Quartz.Attributes;
using Lectory.Server.Handlers.Library;
using Quartz;

namespace Lectory.Server.Jobs
{
    [JobTrigger(seconds: 30)]
    public class MediaRemovalJob(IMediator mediator) : IJob
    {
        public Task Execute(IJobExecutionContext context) => mediator.Send(new CleanRemovedMedia(), context.CancellationToken);
    }
}
