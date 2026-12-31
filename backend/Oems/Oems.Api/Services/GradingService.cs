using Microsoft.EntityFrameworkCore;
using Oems.Api.Data;
using Oems.Api.Models;

namespace Oems.Api.Services;

public interface IGradingService
{
    /// <summary>Grades a submitted attempt and stores its Result. Safe to call twice: it grades only once.</summary>
    Task GradeAsync(int attemptId);
}

/// <summary>Compares an attempt's saved answers with the answer key and stores the Result (US-16).</summary>
public class GradingService : IGradingService
{
    private readonly OemsDbContext _db;

    public GradingService(OemsDbContext db) => _db = db;

    public async Task GradeAsync(int attemptId)
    {
        if (await _db.Results.AnyAsync(r => r.AttemptId == attemptId)) return;

        var exam = await (from a in _db.Attempts.AsNoTracking()
                          join e in _db.Exams.AsNoTracking() on a.ExamId equals e.ExamId
                          where a.AttemptId == attemptId
                          select e).FirstAsync();
        var questions = await _db.Questions.AsNoTracking().Include(q => q.Options)
            .Where(q => q.ExamId == exam.ExamId).ToListAsync();
        var answers = await _db.Answers.AsNoTracking().Where(a => a.AttemptId == attemptId)
            .ToDictionaryAsync(a => a.QuestionId, a => a.SelectedOptionId);

        var graded = questions.Select(q => new GradedQuestion(
            q.Marks,
            q.Options.FirstOrDefault(o => o.IsCorrect)?.OptionId,
            answers.TryGetValue(q.QuestionId, out var selected) ? selected : (int?)null));
        var grade = GradingCalculator.Calculate(graded, exam.PassingMark);
        if (grade.TotalMarks <= 0) return; // the database requires TotalMarks above 0

        _db.Results.Add(new Result
        {
            AttemptId = attemptId,
            ObtainedMarks = grade.ObtainedMarks,
            TotalMarks = grade.TotalMarks,
            IsPassed = grade.IsPassed,
            GradedAt = DateTime.UtcNow
        });
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Another request graded the same attempt a moment earlier (Result.AttemptId is unique). Nothing to do.
        }
    }
}
