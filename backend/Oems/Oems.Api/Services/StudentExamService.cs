using Microsoft.EntityFrameworkCore;
using Oems.Api.Data;
using Oems.Api.Dtos;
using Oems.Api.Middleware;
using Oems.Api.Models;

namespace Oems.Api.Services;

public interface IStudentExamService
{
    Task<List<StudentExamDto>> ListAsync(int studentId);
    Task<StudentExamDto> GetAsync(int examId, int studentId);
    Task<AttemptDto> StartAsync(int examId, int studentId);
    Task<AttemptDto> GetAttemptAsync(int attemptId, int studentId);
    Task<SavedAnswerDto> SaveAnswerAsync(int attemptId, int questionId, int selectedOptionId, int studentId);
}

/// <summary>
/// What a student can do before submitting: see assigned exams (US-02), start the single attempt (US-03),
/// save answers (US-04) and get the data for the countdown (US-05). Submitting is workstream 5.
/// </summary>
public class StudentExamService : IStudentExamService
{
    // The browser saves an answer a moment before the countdown ends; allow for slow networks.
    private static readonly TimeSpan SaveGrace = TimeSpan.FromSeconds(5);

    private readonly OemsDbContext _db;
    private readonly IActivityLogger _log;
    private readonly ISubmissionService _submissions;

    public StudentExamService(OemsDbContext db, IActivityLogger log, ISubmissionService submissions)
    {
        _db = db;
        _log = log;
        _submissions = submissions;
    }

    // ---------------------------------------------------------------- US-02: list and details

    public async Task<List<StudentExamDto>> ListAsync(int studentId)
    {
        await _submissions.FinalizeExpiredAsync(studentId: studentId); // US-08: close attempts whose time is over
        var exams = await AssignedExams(studentId).OrderBy(e => e.StartTime).ToListAsync();
        var attempts = await _db.Attempts.AsNoTracking().Where(a => a.StudentId == studentId).ToListAsync();
        var counts = await CountsAsync(exams.Select(e => e.ExamId).ToList());
        var now = DateTime.UtcNow;
        return exams.Select(e => ToDto(e, attempts.FirstOrDefault(a => a.ExamId == e.ExamId), counts, now)).ToList();
    }

    public async Task<StudentExamDto> GetAsync(int examId, int studentId)
    {
        await _submissions.FinalizeExpiredAsync(studentId: studentId);
        var exam = await FindAssignedExamAsync(examId, studentId);
        var attempt = await _db.Attempts.AsNoTracking().FirstOrDefaultAsync(a => a.ExamId == examId && a.StudentId == studentId);
        var counts = await CountsAsync(new List<int> { examId });
        return ToDto(exam, attempt, counts, DateTime.UtcNow);
    }

    // ---------------------------------------------------------------- US-03: start

    public async Task<AttemptDto> StartAsync(int examId, int studentId)
    {
        var exam = await FindAssignedExamAsync(examId, studentId);

        if (await _db.Attempts.AnyAsync(a => a.ExamId == examId && a.StudentId == studentId))
            throw new ApiException(StatusCodes.Status409Conflict, "You have already started this exam. An exam can be taken only once.");

        var now = DateTime.UtcNow;
        var phase = ExamRules.GetPhase(exam, now);
        if (phase == ExamRules.Scheduled)
            throw new ApiException(StatusCodes.Status403Forbidden, "This exam has not started yet.");
        if (phase == ExamRules.Closed)
            throw new ApiException(StatusCodes.Status403Forbidden, "The deadline for this exam has passed.");

        var questionCount = await _db.Questions.CountAsync(q => q.ExamId == examId);
        if (questionCount == 0)
            throw new ApiException(StatusCodes.Status409Conflict, "This exam has no questions yet. Please contact your instructor.");

        var attempt = new Attempt { ExamId = examId, StudentId = studentId, StartedAt = now };
        _db.Attempts.Add(attempt);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two clicks at once: the database allows only one attempt per student and exam.
            throw new ApiException(StatusCodes.Status409Conflict, "You have already started this exam. An exam can be taken only once.");
        }

        await _log.LogAsync(studentId, "ExamStarted", attempt.AttemptId, $"Exam {examId}");
        return await GetAttemptAsync(attempt.AttemptId, studentId);
    }

    // ---------------------------------------------------------------- US-03 and US-05: the attempt

    public async Task<AttemptDto> GetAttemptAsync(int attemptId, int studentId)
    {
        await _submissions.FinalizeExpiredAsync(studentId: studentId);
        var attempt = await FindOwnAttemptAsync(attemptId, studentId);
        var exam = await _db.Exams.AsNoTracking().FirstAsync(e => e.ExamId == attempt.ExamId);
        var submitted = attempt.SubmittedAt != null;

        var dto = new AttemptDto
        {
            AttemptId = attempt.AttemptId,
            ExamId = exam.ExamId,
            Title = exam.Title,
            StartedAt = Utc(attempt.StartedAt),
            EndsAt = Utc(ExamRules.GetAttemptEnd(attempt.StartedAt, exam.DurationMinutes, exam.Deadline)),
            ServerTime = DateTime.UtcNow,
            IsSubmitted = submitted,
            SubmittedAt = attempt.SubmittedAt is null ? null : Utc(attempt.SubmittedAt.Value)
        };
        if (submitted) return dto;

        var questions = await _db.Questions.AsNoTracking().Include(q => q.Options)
            .Where(q => q.ExamId == exam.ExamId).OrderBy(q => q.DisplayOrder).ToListAsync();

        // IsCorrect is deliberately not copied: the student must never receive the answer key.
        dto.Questions = questions.Select(q => new StudentQuestionDto
        {
            QuestionId = q.QuestionId,
            QuestionText = q.QuestionText,
            QuestionType = q.QuestionType,
            Marks = q.Marks,
            Options = q.Options.OrderBy(o => o.DisplayOrder)
                .Select(o => new StudentOptionDto { OptionId = o.OptionId, OptionText = o.OptionText }).ToList()
        }).ToList();

        dto.Answers = await _db.Answers.AsNoTracking().Where(a => a.AttemptId == attemptId)
            .Select(a => new SavedAnswerDto { QuestionId = a.QuestionId, SelectedOptionId = a.SelectedOptionId, SavedAt = a.SavedAt })
            .ToListAsync();
        return dto;
    }

    // ---------------------------------------------------------------- US-04: save an answer

    public async Task<SavedAnswerDto> SaveAnswerAsync(int attemptId, int questionId, int selectedOptionId, int studentId)
    {
        var attempt = await FindOwnAttemptAsync(attemptId, studentId);
        if (attempt.SubmittedAt != null)
            throw new ApiException(StatusCodes.Status409Conflict, "This exam has already been submitted. Answers can no longer be changed.");

        var exam = await _db.Exams.AsNoTracking().FirstAsync(e => e.ExamId == attempt.ExamId);
        var endsAt = ExamRules.GetAttemptEnd(attempt.StartedAt, exam.DurationMinutes, exam.Deadline);
        if (DateTime.UtcNow > endsAt + SaveGrace)
        {
            await _submissions.FinalizeExpiredAsync(studentId: studentId); // US-08: submit it now
            throw new ApiException(StatusCodes.Status409Conflict, "Time is over. Answers can no longer be changed.");
        }

        // The question must belong to this attempt's exam, and the option to that question.
        var questionInExam = await _db.Questions.AnyAsync(q => q.QuestionId == questionId && q.ExamId == attempt.ExamId);
        if (!questionInExam)
            throw new ApiException(StatusCodes.Status404NotFound, "Question not found in this exam.");
        var optionInQuestion = await _db.QuestionOptions.AnyAsync(o => o.OptionId == selectedOptionId && o.QuestionId == questionId);
        if (!optionInQuestion)
            throw new ApiException(StatusCodes.Status400BadRequest, "Validation failed.", new List<string> { "The selected option does not belong to this question." });

        var answer = await _db.Answers.FirstOrDefaultAsync(a => a.AttemptId == attemptId && a.QuestionId == questionId);
        if (answer is null)
        {
            answer = new Answer { AttemptId = attemptId, QuestionId = questionId };
            _db.Answers.Add(answer);
        }
        answer.SelectedOptionId = selectedOptionId;
        answer.SavedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return new SavedAnswerDto { QuestionId = questionId, SelectedOptionId = selectedOptionId, SavedAt = Utc(answer.SavedAt) };
    }

    // ---------------------------------------------------------------- helpers

    private IQueryable<Exam> AssignedExams(int studentId) =>
        from a in _db.ExamAssignments.AsNoTracking()
        join e in _db.Exams.AsNoTracking() on a.ExamId equals e.ExamId
        where a.StudentId == studentId && e.Status == "Published"
        select e;

    /// <summary>
    /// 404 when the exam does not exist or is still a draft; 403 when it exists but is assigned to someone else.
    /// </summary>
    private async Task<Exam> FindAssignedExamAsync(int examId, int studentId)
    {
        var exam = await _db.Exams.AsNoTracking().FirstOrDefaultAsync(e => e.ExamId == examId && e.Status == "Published")
                   ?? throw new ApiException(StatusCodes.Status404NotFound, "Exam not found.");
        var assigned = await _db.ExamAssignments.AnyAsync(a => a.ExamId == examId && a.StudentId == studentId);
        if (!assigned)
            throw new ApiException(StatusCodes.Status403Forbidden, "This exam is not assigned to you.");
        return exam;
    }

    // Someone else's attempt is reported as "not found", so its existence is not revealed.
    private async Task<Attempt> FindOwnAttemptAsync(int attemptId, int studentId) =>
        await _db.Attempts.FirstOrDefaultAsync(a => a.AttemptId == attemptId && a.StudentId == studentId)
        ?? throw new ApiException(StatusCodes.Status404NotFound, "Attempt not found.");

    private async Task<Dictionary<int, (int Count, decimal Marks)>> CountsAsync(List<int> examIds)
    {
        var rows = await _db.Questions.AsNoTracking().Where(q => examIds.Contains(q.ExamId))
            .GroupBy(q => q.ExamId)
            .Select(g => new { ExamId = g.Key, Count = g.Count(), Marks = g.Sum(q => q.Marks) })
            .ToListAsync();
        return rows.ToDictionary(r => r.ExamId, r => (r.Count, r.Marks));
    }

    private static StudentExamDto ToDto(Exam e, Attempt? attempt, Dictionary<int, (int Count, decimal Marks)> counts, DateTime now)
    {
        counts.TryGetValue(e.ExamId, out var c);
        return new StudentExamDto
        {
            ExamId = e.ExamId,
            Title = e.Title,
            Description = e.Description,
            DurationMinutes = e.DurationMinutes,
            StartTime = Utc(e.StartTime),
            Deadline = Utc(e.Deadline),
            QuestionCount = c.Count,
            TotalMarks = c.Marks,
            Status = GetStatus(e, attempt, now),
            AttemptId = attempt?.AttemptId
        };
    }

    /// <summary>Scheduled, Open, InProgress, Submitted or Closed, from the student's point of view.</summary>
    private static string GetStatus(Exam e, Attempt? attempt, DateTime now)
    {
        if (attempt is not null)
        {
            if (attempt.SubmittedAt != null) return "Submitted";
            var endsAt = ExamRules.GetAttemptEnd(attempt.StartedAt, e.DurationMinutes, e.Deadline);
            return now <= endsAt ? "InProgress" : "Closed";
        }
        return ExamRules.GetPhase(e, now); // Scheduled, Open or Closed
    }

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
