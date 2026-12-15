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
        public const string LessonId = "LessonId";

        public Task Execute(IJobExecutionContext context)
        {
            JobDataMap data = context.MergedJobDataMap;
            Guid? lesson = data.ContainsKey(LessonId) ? Guid.Parse(data.GetString(LessonId)!) : null;
            return mediator.Send(new GenerateWhisperSubtitles(lesson), context.CancellationToken);
        }
    }
}
