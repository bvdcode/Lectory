// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.EntityFrameworkCore.Database;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Database
{
    public class LectoryDbContext(DbContextOptions<LectoryDbContext> options)
        : AuditedDbContext(options), IDataProtectionKeyContext
    {
        public DbSet<CourseExportClaim> CourseExportClaims => Set<CourseExportClaim>();
        public DbSet<CourseFavorite> CourseFavorites => Set<CourseFavorite>();
        public DbSet<MediaRemoval> MediaRemovals => Set<MediaRemoval>();
        public DbSet<CourseBlock> CourseBlocks => Set<CourseBlock>();
        public DbSet<Course> Courses => Set<Course>();
        public DbSet<CourseAuthor> CourseAuthors => Set<CourseAuthor>();
        public DbSet<LessonPlayback> LessonPlaybacks => Set<LessonPlayback>();
        public DbSet<LessonAttachment> LessonAttachments => Set<LessonAttachment>();
        public DbSet<LessonSubtitleSegment> LessonSubtitleSegments => Set<LessonSubtitleSegment>();
        public DbSet<WhisperConfiguration> WhisperConfigurations => Set<WhisperConfiguration>();
        public DbSet<WhisperLessonResult> WhisperLessonResults => Set<WhisperLessonResult>();
        public DbSet<LessonNote> LessonNotes => Set<LessonNote>();
        public DbSet<LessonCompletion> LessonCompletions => Set<LessonCompletion>();
        public DbSet<Lesson> Lessons => Set<Lesson>();
        public DbSet<User> Users => Set<User>();
        public DbSet<AccountSession> AccountSessions => Set<AccountSession>();
        public DbSet<TrustedProxySetting> TrustedProxySettings => Set<TrustedProxySetting>();
        public DbSet<OpenIdProvider> OpenIdProviders => Set<OpenIdProvider>();
        public DbSet<ExternalIdentity> ExternalIdentities => Set<ExternalIdentity>();
        public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
        public DbSet<PushSigningKey> PushSigningKeys => Set<PushSigningKey>();
        public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
    }
}
