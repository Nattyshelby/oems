using Microsoft.EntityFrameworkCore;
using Oems.Api.Data;
using Oems.Api.Dtos;
using Oems.Api.Middleware;
using Oems.Api.Models;

namespace Oems.Api.Services;

public interface IExamService
{
    Task<List<ExamDto>> ListAsync(int instructorId);
    Task<ExamDto> GetAsync(int id, int instructorId);
    Task<ExamDto> CreateAsync(ExamRequest request, int instructorId);
    Task<ExamDto> UpdateAsync(int id, ExamRequest request, int instructorId);
    Task DeleteAsync(int id, int instructorId);
    Task<ExamDto> PublishAsync(int id, int instructorId);
    Task<List<StudentDto>> SearchStudentsAsync(string? search);
    Task<List<AssignedStudentDto>> GetAssignmentsAsync(int id, int instructorId);
    Task<List<AssignedStudentDto>> SetAssignmentsAsync(int id, IEnumerable<int> studentIds, int instructorId);
}

/// <summary>Business rules for creating, scheduling, publishing and assigning exams (US-11, US-13).</summary>
public class ExamService : IExamService
{
    private const int MinQuestionsToPublish = 5;
    private readonly OemsDbContext _db;

    public ExamService(OemsDbContext db) => _db = db;

    // ---------------------------------------------------------------- queries

    public async Task<List<ExamDto>> ListAsync(int instructorId)
    {
        var rows = await Rows(_db.Exams.AsNoTracking().Where(e => e.InstructorId == instructorId))
            .OrderByDescending(r => r.StartTime).ToListAsync();
        var now = DateTime.UtcNow;
        return rows.Select(r => ToDto(r, now)).ToList();
    }

    public async Task<ExamDto> GetAsync(int id, int instructorId)
    {
        var row = await Rows(_db.Exams.AsNoTracking().Where(e => e.ExamId == id && e.InstructorId == instructorId))
            .FirstOrDefaultAsync();
        return row is null ? throw NotFound() : ToDto(row, DateTime.UtcNow);
    }

    // ---------------------------------------------------------------- create, update, delete

    public async Task<ExamDto> CreateAsync(ExamRequest r, int instructorId)
    {
        var (start, deadline) = ValidateSchedule(r);

        var exam = new Exam
        {
            InstructorId = instructorId,
            Title = r.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim(),
            DurationMinutes = r.DurationMinutes,
            StartTime = start,
            Deadline = deadline,
            PassingMark = r.PassingMark,
            Status = "Draft",
            IsResultsPublished = false,
            CreatedAt = DateTime.UtcNow
        };
        _db.Exams.Add(exam);
        await _db.SaveChangesAsync();
        return await GetAsync(exam.ExamId, instructorId);
    }

    public async Task<ExamDto> UpdateAsync(int id, ExamRequest r, int instructorId)
    {
        var exam = await FindOwnedAsync(id, instructorId);
        await EnsureNoAttemptsAsync(id, "changed");

        var (start, deadline) = ValidateSchedule(r);
        exam.Title = r.Title.Trim();
        exam.Description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim();
        exam.DurationMinutes = r.DurationMinutes;
        exam.StartTime = start;
        exam.Deadline = deadline;
        exam.PassingMark = r.PassingMark;
        await _db.SaveChangesAsync();
        return await GetAsync(id, instructorId);
    }

    public async Task DeleteAsync(int id, int instructorId)
    {
        var exam = await FindOwnedAsync(id, instructorId);
        await EnsureNoAttemptsAsync(id, "deleted");

        // The database deletes the exam's questions, options and assignments with it (ON DELETE CASCADE).
        _db.Exams.Remove(exam);
        await _db.SaveChangesAsync();
    }

    // ---------------------------------------------------------------- publish

    public async Task<ExamDto> PublishAsync(int id, int instructorId)
    {
        var exam = await _db.Exams
            .Include(e => e.Questions).ThenInclude(q => q.Options)
            .FirstOrDefaultAsync(e => e.ExamId == id && e.InstructorId == instructorId)
            ?? throw NotFound();

        if (exam.Status == "Published")
            throw new ApiException(StatusCodes.Status409Conflict, "This exam is already published.");

        // 1. Every question must be valid, and there must be at least five of them.
        var problems = new List<string>();
        var ordered = exam.Questions.OrderBy(q => q.DisplayOrder).ToList();
        foreach (var q in ordered)
        {
            var problem = DescribeQuestionProblem(q);
            if (problem != null) problems.Add($"Question {q.DisplayOrder}: {problem}");
        }
        var validCount = ordered.Count - problems.Count;
        if (validCount < MinQuestionsToPublish)
        {
            problems.Insert(0, $"An exam needs at least {MinQuestionsToPublish} valid questions before it can be published. This exam has {validCount}.");
            throw new ApiException(StatusCodes.Status409Conflict, "The exam cannot be published yet.", problems);
        }
        if (problems.Count > 0)
            throw new ApiException(StatusCodes.Status409Conflict, "The exam cannot be published yet.", problems);

        // 2. The passing mark must be reachable.
        var totalMarks = ordered.Sum(q => q.Marks);
        if (exam.PassingMark > totalMarks)
            throw new ApiException(StatusCodes.Status409Conflict, "The exam cannot be published yet.",
                new List<string> { $"The passing mark ({exam.PassingMark}) is higher than the total marks ({totalMarks})." });

        // 3. Publishing an exam whose deadline has passed would make it unusable.
        if (exam.Deadline <= DateTime.UtcNow)
            throw new ApiException(StatusCodes.Status409Conflict, "The exam cannot be published yet.",
                new List<string> { "The deadline has already passed. Change the schedule first." });

        exam.Status = "Published";
        await _db.SaveChangesAsync();
        return await GetAsync(id, instructorId);
    }

    // ---------------------------------------------------------------- students (US-13)

    public async Task<List<StudentDto>> SearchStudentsAsync(string? search)
    {
        var query = _db.Users.AsNoTracking().Where(u => u.IsActive && u.Role.RoleName == "Student");
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(u => u.FullName.Contains(s) || u.UserCode.Contains(s) || u.Username.Contains(s));
        }
        return await query.OrderBy(u => u.FullName).Take(100)
            .Select(u => new StudentDto { UserId = u.UserId, FullName = u.FullName, UserCode = u.UserCode })
            .ToListAsync();
    }

    public async Task<List<AssignedStudentDto>> GetAssignmentsAsync(int id, int instructorId)
    {
        await FindOwnedAsync(id, instructorId);
        return await LoadAssignmentsAsync(id);
    }

    /// <summary>Replaces the set of students who may take the exam with the given list.</summary>
    public async Task<List<AssignedStudentDto>> SetAssignmentsAsync(int id, IEnumerable<int> studentIds, int instructorId)
    {
        await FindOwnedAsync(id, instructorId);
        var wanted = studentIds.Distinct().ToList();

        var validIds = await _db.Users
            .Where(u => wanted.Contains(u.UserId) && u.IsActive && u.Role.RoleName == "Student")
            .Select(u => u.UserId).ToListAsync();
        if (validIds.Count != wanted.Count)
            throw new ApiException(StatusCodes.Status400BadRequest, "Validation failed.",
                new List<string> { "Only active students can be assigned to an exam." });

        var current = await _db.ExamAssignments.Where(a => a.ExamId == id).ToListAsync();
        var toRemove = current.Where(a => !wanted.Contains(a.StudentId)).ToList();
        var toAdd = wanted.Except(current.Select(a => a.StudentId)).ToList();

        // A student who already started the exam keeps access: their attempt depends on the assignment.
        var removeIds = toRemove.Select(a => a.StudentId).ToList();
        var blocked = await _db.Attempts.Where(a => a.ExamId == id && removeIds.Contains(a.StudentId)).AnyAsync();
        if (blocked)
            throw new ApiException(StatusCodes.Status409Conflict,
                "Students who have already started this exam cannot be removed from it.");

        _db.ExamAssignments.RemoveRange(toRemove);
        _db.ExamAssignments.AddRange(toAdd.Select(sid => new ExamAssignment { ExamId = id, StudentId = sid, AssignedAt = DateTime.UtcNow }));
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new ApiException(StatusCodes.Status409Conflict, "The assignments could not be saved. Please try again.");
        }
        return await LoadAssignmentsAsync(id);
    }

    // ---------------------------------------------------------------- helpers

    private async Task<Exam> FindOwnedAsync(int id, int instructorId) =>
        await _db.Exams.FirstOrDefaultAsync(e => e.ExamId == id && e.InstructorId == instructorId)
        ?? throw NotFound();

    // Another instructor's exam is reported as "not found", so its existence is not revealed.
    private static ApiException NotFound() => new(StatusCodes.Status404NotFound, "Exam not found.");

    private async Task EnsureNoAttemptsAsync(int examId, string action)
    {
        if (await _db.Attempts.AnyAsync(a => a.ExamId == examId))
            throw new ApiException(StatusCodes.Status409Conflict,
                $"Students have already started this exam, so it cannot be {action}.");
    }

    /// <summary>Checks the rules that depend on more than one field. Returns the start and deadline in UTC.</summary>
    private static (DateTime Start, DateTime Deadline) ValidateSchedule(ExamRequest r)
    {
        var start = ExamRules.ToUtc(r.StartTime!.Value);
        var deadline = ExamRules.ToUtc(r.Deadline!.Value);
        var details = new List<string>();

        if (deadline <= start)
            details.Add("The deadline must be later than the start time.");
        else if (r.DurationMinutes > (deadline - start).TotalMinutes)
            details.Add($"The duration ({r.DurationMinutes} minutes) is longer than the time between the start and the deadline ({(int)(deadline - start).TotalMinutes} minutes).");

        if (details.Count > 0)
            throw new ApiException(StatusCodes.Status400BadRequest, "Validation failed.", details);
        return (start, deadline);
    }

    /// <summary>Null when the question can be published; otherwise a short reason.</summary>
    private static string? DescribeQuestionProblem(Question q)
    {
        if (string.IsNullOrWhiteSpace(q.QuestionText)) return "the question text is empty.";
        var optionCount = q.Options.Count;
        var correct = q.Options.Count(o => o.IsCorrect);

        if (q.QuestionType == "TrueFalse" && optionCount != 2) return "a true/false question needs exactly two options.";
        if (q.QuestionType == "MCQ" && optionCount < 2) return "a multiple-choice question needs at least two options.";
        if (correct != 1) return "it needs exactly one correct option.";
        return null;
    }

    private async Task<List<AssignedStudentDto>> LoadAssignmentsAsync(int examId) =>
        await (from a in _db.ExamAssignments.AsNoTracking().Where(a => a.ExamId == examId)
               join u in _db.Users.AsNoTracking() on a.StudentId equals u.UserId
               orderby u.FullName
               select new AssignedStudentDto
               {
                   UserId = u.UserId,
                   FullName = u.FullName,
                   UserCode = u.UserCode,
                   HasAttempt = _db.Attempts.Any(t => t.ExamId == examId && t.StudentId == u.UserId)
               }).ToListAsync();

    // One query returns the exam together with its counts.
    private IQueryable<ExamRow> Rows(IQueryable<Exam> exams) =>
        exams.Select(e => new ExamRow
        {
            ExamId = e.ExamId,
            Title = e.Title,
            Description = e.Description,
            DurationMinutes = e.DurationMinutes,
            StartTime = e.StartTime,
            Deadline = e.Deadline,
            PassingMark = e.PassingMark,
            Status = e.Status,
            IsResultsPublished = e.IsResultsPublished,
            QuestionCount = e.Questions.Count(),
            TotalMarks = e.Questions.Sum(q => (decimal?)q.Marks) ?? 0m,
            AssignedCount = e.Assignments.Count(),
            HasAttempts = _db.Attempts.Any(a => a.ExamId == e.ExamId)
        });

    private static ExamDto ToDto(ExamRow r, DateTime now) => new()
    {
        ExamId = r.ExamId,
        Title = r.Title,
        Description = r.Description,
        DurationMinutes = r.DurationMinutes,
        StartTime = DateTime.SpecifyKind(r.StartTime, DateTimeKind.Utc),
        Deadline = DateTime.SpecifyKind(r.Deadline, DateTimeKind.Utc),
        PassingMark = r.PassingMark,
        Status = r.Status,
        Phase = ExamRules.GetPhase(r.Status, r.StartTime, r.Deadline, now),
        IsResultsPublished = r.IsResultsPublished,
        QuestionCount = r.QuestionCount,
        TotalMarks = r.TotalMarks,
        AssignedCount = r.AssignedCount,
        HasAttempts = r.HasAttempts
    };

    private class ExamRow
    {
        public int ExamId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DurationMinutes { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime Deadline { get; set; }
        public decimal PassingMark { get; set; }
        public string Status { get; set; } = string.Empty;
        public bool IsResultsPublished { get; set; }
        public int QuestionCount { get; set; }
        public decimal TotalMarks { get; set; }
        public int AssignedCount { get; set; }
        public bool HasAttempts { get; set; }
    }
}
