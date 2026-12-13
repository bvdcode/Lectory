// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Extensions;
using Lectory.Server.Hubs;
using Lectory.Server.Services;

namespace Lectory.Server
{
    public class Program
    {
        public static Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
            builder.Services.AddAccounts();
            builder.Services.AddCourseTransfer();
            builder.Services.AddWhisperSubtitles();
            builder.Services.AddControllersWithViews();
            builder.Services.AddHealthChecks();
            builder.Services.AddMemoryCache();
            builder.Services.AddMediator();
            builder.Services.AddSignalR();
            builder.Services.AddClientAddressForwarding();
            builder.Services.AddSingleton<MediaLibrary>();
            builder.Services.AddSingleton<RemovedMediaFiles>();
            builder.Services.AddSingleton<CourseCoverStorage>();
            builder.Services.AddSingleton<LessonCoverStorage>();
            builder.Services.AddSingleton<QuizPackages>();
            builder.Services.AddSingleton<LessonAttachmentStorage>();
            builder.Services.AddSingleton<LessonPreviews>();
            builder.Services.AddSingleton<AudioLessonWaveform>();

            WebApplication app = builder.Build();
            app.UseClientAddressForwarding();
            app.UseDefaultFiles();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthentication();
            app.UseRateLimiter();
            app.UseAuthorization();
            app.MapControllers();
            app.MapHub<StudyHub>("/api/library/live", options => options.CloseOnAuthenticationExpiration = true);
            app.MapHealthChecks("/health");
            app.MapFallbackToFile("/library", "index.html");
            app.MapFallbackToFile("/library/categories/{id:guid}", "index.html");
            app.MapFallbackToFile("/library/lessons/{id:guid}", "index.html");
            app.MapFallbackToFile("/profile", "index.html");
            app.MapFallbackToFile("/admin", "index.html");

            return app.RunAsync();
        }
    }
}
