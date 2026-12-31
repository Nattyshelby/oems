using Microsoft.EntityFrameworkCore;
using Oems.Api.Data;
using Oems.Api.Dtos;
using Oems.Api.Middleware;
using Oems.Api.Models;

namespace Oems.Api.Services;

public interface ISubmissionService
{
    Task<SubmissionDto> SubmitAsync(int attemptId, int studentId);
    Task<SubmissionDto> AutoSubmitAsync(int attemptId, int studentId);
    Task<SubmissionDto> GetAsync(int attemptId, int studentId);

    /// <summary>
    /// Submits every attempt whose time is over (Automatic). Optionally limited to one student or one exam.
    /// Called when pages are read, before publishing results, and every 30 seconds by a background service.
    /// </summary>
    Task FinalizeExpiredAsync(int? studentId = null, int? examId = null);
}

/// <summary>Manual submission (US-07), automatic submission (US-08) and the grading that follows (US-16).</summary>
public class SubmissionService : ISubmissionService
{
    // Answers saved in the last seconds may still be on their way: wait this long before closing an expired attempt.
    private static readonly TimeSpan SaveGrace = TimeSpan.FromSeconds(5);
    // The browser's countdown may reach zero a moment before the server's clock does.
    private static readonly TimeSpan EarlyTolerance = TimeSpan.FromSeconds(2);

    private readonly OemsDbContext _db;
    private readonly IGradingService _grading;
    private readonly IActivityLogger _log;

    public SubmissionService(OemsDbContext db, IGradingService grading, IActivityLogger log)
    {
        _db = db;
        _grading = grading;
        _log = log;
    }

    // ---------------------------------------------------------------- US-07: manual

    public async Task<SubmissionDto> SubmitAsync(int attemptId, int studentId)
    {
        var (attempt, exam) = await LoadOwnAsync(attemptId, studentId);
        if (attempt.SubmittedAt == null)
        {
            var now = DateTime.UtcNow;
            var endsAt = ExamRules.GetAttemptEnd(attempt.StartedAt, exam.DurationMinutes, exam.Deadline);
            if (now > endsAt + SaveGrace)
                await FinalizeAsync(attempt, "Automatic", endsAt);   // too late to count as a manual submission
            else
                await FinalizeAsync(attempt, "Manual", now > endsAt ? endsAt : now);
        }
        // An attempt that is already submitted is returned as it is: there is never a second submission.
        return await BuildAsync(attemptId, studentId);
    }

    // ---------------------------------------------------------------- US-08: automatic

    public async Task<SubmissionDto> AutoSubmitAsync(int attemptId, int studentId)
    {
        var (attempt, exam) = await LoadOwnAsync(attemptId, studentId);
        if (attempt.SubmittedAt == null)
        {
            var now = DateTime.UtcNow;
            var endsAt = ExamRules.GetAttemptEnd(attempt.StartedAt, exam.DurationMinutes, exam.Deadline);
            if (now < endsAt - EarlyTolerance)
                throw new ApiException(StatusCodes.Status409Conflict, "The time for this exam is not over yet.");
            await FinalizeAsync(attempt, "Automatic", now > endsAt ? endsAt : now);
        }
        return await BuildAsync(attemptId, studentId);
    }

    public async Task<SubmissionDto> GetAsync(int attemptId, int studentId)
    {
        await FinalizeExpiredAsync(studentId: studentId);
        await LoadOwnAsync(attemptId, studentId);
        return await BuildAsync(attemptId, studentId);
    }

    public async Task FinalizeExpiredAsync(int? studentId = null, int? examId = null)
    {
        var query = from a in _db.Attempts.AsNoTracking()
                    join e in _db.Exams.AsNoTracking() on a.ExamId equals e.ExamId
                    where a.SubmittedAt == null
                    select new { Attempt = a, Exam = e };
        if (studentId != null) query = query.Where(x => x.Attempt.StudentId == studentId);
        if (examId != null) query = query.Where(x => x.Attempt.ExamId == examId);

        var open = await query.ToListAsync();
        var now = DateTime.UtcNow;
        foreach (var x in open)
        {
            var endsAt = ExamRules.GetAttemptEnd(x.Attempt.StartedAt, x.Exam.DurationMinutes, x.Exam.Deadline);
            if (now > endsAt + SaveGrace)
                await FinalizeAsync(x.Attempt, "Automatic", endsAt);
        }
    }

    // ---------------------------------------------------------------- the one place that submits

    /// <summary>
    /// Marks the attempt as submitted and grades it. The UPDATE only matches an attempt that is still open, so when
    /// two requests arrive together exactly one of them wins; the other does nothing.
    /// </summary>
    private async Task FinalizeAsync(Attempt attempt, string type, DateTime submittedAt)
    {
        if (submittedAt < attempt.StartedAt) submittedAt = attempt.StartedAt;

        var rows = await _db.Attempts
            .Where(a => a.AttemptId == attempt.AttemptId && a.SubmittedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.SubmittedAt, (DateTime?)submittedAt)
                .SetProperty(a => a.SubmissionType, type));
        if (rows == 0) return;

        await _grading.GradeAsync(attempt.AttemptId);
        await _log.LogAsync(attempt.StudentId, "ExamSubmitted", attempt.AttemptId, type);
    }

    // ---------------------------------------------------------------- helpers

    // Someone else's attempt is reported as "not found", so its existence is not revealed.
    private async Task<(Attempt Attempt, Exam Exam)> LoadOwnAsync(int attemptId, int studentId)
    {
        var attempt = await _db.Attempts.AsNoTracking().FirstOrDefaultAsync(a => a.AttemptId == attemptId && a.StudentId == studentId)
                      ?? throw new ApiException(StatusCodes.Status404NotFound, "Attempt not found.");
        var exam = await _db.Exams.AsNoTracking().FirstAsync(e => e.ExamId == attempt.ExamId);
        return (attempt, exam);
    }

    private async Task<SubmissionDto> BuildAsync(int attemptId, int studentId)
    {
        var (attempt, exam) = await LoadOwnAsync(attemptId, studentId);
        return new SubmissionDto
        {
            AttemptId = attempt.AttemptId,
            ExamId = exam.ExamId,
            Title = exam.Title,
            IsSubmitted = attempt.SubmittedAt != null,
            SubmittedAt = attempt.SubmittedAt is null ? null : DateTime.SpecifyKind(attempt.SubmittedAt.Value, DateTimeKind.Utc),
            SubmissionType = attempt.SubmissionType,
            AnsweredCount = await _db.Answers.CountAsync(a => a.AttemptId == attemptId),
            QuestionCount = await _db.Questions.CountAsync(q => q.ExamId == exam.ExamId)
        };
    }
}
