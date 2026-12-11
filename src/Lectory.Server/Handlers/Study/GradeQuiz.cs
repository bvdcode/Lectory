// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Models.Quiz;
using Lectory.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Lectory.Server.Handlers.Study
{
    internal record GradeQuiz(Guid User, Guid Lesson, Guid Version, int[][] Answers) : IRequest<QuizScore?>;
    internal class GradeQuizHandler(LectoryDbContext db, QuizPackages packages, IMediator mediator)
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
            if (correct == doc.Questions.Length)
            {
                LibraryWriteStatus recorded = await mediator.Send(new RecordLessonCompletion(request.User, request.Lesson, courseId, request.Version), ct);
                if (recorded is LibraryWriteStatus.Missing)
                {
                    return null;
                }
            }
            return new(correct,doc.Questions.Length);
        }
    }
}
