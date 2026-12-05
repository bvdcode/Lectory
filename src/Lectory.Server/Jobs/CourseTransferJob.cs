// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Quartz.Attributes;
using Lectory.Server.Handlers.Transfers;
using Quartz;

namespace Lectory.Server.Jobs
{
    [JobTrigger(seconds: 5)]
    public class CourseTransferJob(IMediator mediator) : IJob
    {
        public Task Execute(IJobExecutionContext context) => mediator.Send(new ProcessQueuedCourseTransfers(), context.CancellationToken);
    }
}
