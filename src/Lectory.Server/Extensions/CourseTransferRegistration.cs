// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Quartz.Extensions;
using Lectory.Server.Services.Transfers;

namespace Lectory.Server.Extensions
{
    internal static class CourseTransferRegistration
    {
        public static IServiceCollection AddCourseTransfer(this IServiceCollection services)
        {
            services.AddSingleton<TransferTickets>();
            services.AddSingleton<TransferFiles>();
            services.AddSingleton<TransferOriginPolicy>();
            services.AddSingleton<TransferPeer>();
            services.AddScoped<CourseTransferClient>();
            services.AddSingleton<TransferJobStore>();
            services.AddSingleton<TransferPublishFiles>();
            services.AddQuartzJobs(configureService: options => options.StartDelay = null);
            return services;
        }
    }
}
