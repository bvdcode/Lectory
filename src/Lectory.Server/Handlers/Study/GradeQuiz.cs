// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Hubs;
using Lectory.Server.Models.Dto;
using Lectory.Server.Models.Quiz;
using Lectory.Server.Services;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lectory.Server.Handlers.Study
{
    internal record GradeQuiz(Guid User, Guid Lesson, Guid Version, int[][] Answers) : IRequest<QuizScore?>;
    internal class GradeQuizHandler(LectoryDbContext db, QuizPackages packages, IHubContext<StudyHub> hub, ILogger<GradeQuizHandler> logger)
        : IRequestHandler<GradeQuiz,QuizScore?>
    {
        public async Task<QuizScore?> Handle(GradeQuiz request, CancellationToken ct)
        {
            Guid? course = await db.Lessons.Where(l => l.Id == request.Lesson && l.QuizVersion == request.Version)
                .Select(l => (Guid?)l.CourseId).SingleOrDefaultAsync(ct);
            if (course is not Guid courseId || packages.PathFor(courseId,request.Lesson,request.Version) is not string path) { return null; }
            QuizDocument doc = await QuizPackages.ReadAsync(path, ct);
            if (request.Answers.Length != doc.Questions.Length) { return null; }
            int correct = 0;
            for (int i=0; i<doc.Questions.Length; i++)
            {
                int[] selected = request.Answers[i];
                QuizQuestion q = doc.Questions[i];
                if (selected is null || selected.Length == 0 || selected.Length > q.Choices.Length ||
                    selected.Any(a=>a<0 || a>=q.Choices.Length) || selected.Distinct().Count()!=selected.Length) { return null; }
                if (selected.Order().SequenceEqual(q.Correct.Order())) { correct++; }
            }
            if (correct == doc.Questions.Length && !await db.QuizPasses.AnyAsync(p => p.UserId == request.User &&
                p.LessonId == request.Lesson && p.Version == request.Version,ct))
            {
                db.QuizPasses.Add(new QuizPass { UserId=request.User, LessonId=request.Lesson, Version=request.Version });
                try { await db.SaveChangesAsync(ct); }
                catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
                { logger.LogInformation(e, "Quiz passed concurrently"); }
                catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
                { logger.LogInformation(e, "Quiz removed during grading"); return null; }
                await hub.Clients.User(request.User.ToString()).SendAsync("ProgressChanged",new LessonProgressDto(request.Lesson,courseId,100,DateTime.UtcNow),ct);
            }
            return new(correct,doc.Questions.Length);
        }
    }
}
