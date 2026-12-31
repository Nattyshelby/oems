using Microsoft.EntityFrameworkCore;
using Oems.Api.Data;
using Oems.Api.Dtos;
using Oems.Api.Middleware;

namespace Oems.Api.Services;

public interface IResultService
{
    Task<List<StudentResultDto>> ListForStudentAsync(int studentId);
    Task<StudentResultDto> GetForStudentAsync(int examId, int studentId);
    Task<ResultsPublicationDto> SetPublishedAsync(int examId, int instructorId, bool publish);
}

/// <summary>Showing results to students (US-09) and letting the instructor publish them per exam.</summary>
public class ResultService : IResultService
{
    private readonly OemsDbContext _db;
    private readonly ISubmissionService _submissions;

    public ResultService(OemsDbContext db, ISubmissionService submissions)
    {
        _db = db;
        _submissions = submissions;
    }

    // ---------------------------------------------------------------- student

    /// <summary>Only the student's own results, and only of exams whose results the instructor has published.</summary>
    public async Task<List<StudentResultDto>> ListForStudentAsync(int studentId)
    {
        await _submissions.FinalizeExpiredAsync(studentId: studentId);
        var rows = await QueryFor(studentId).OrderByDescending(x => x.SubmittedAt).ToListAsync();
        return rows.Select(ToDto).ToList();
    }

    public async Task<StudentResultDto> GetForStudentAsync(int examId, int studentId)
    {
        var exam = await _db.Exams.AsNoTracking().FirstOrDefaultAsync(e => e.ExamId == examId && e.Status == "Published")
                   ?? throw new ApiException(StatusCodes.Status404NotFound, "Exam not found.");
        if (!await _db.ExamAssignments.AnyAsync(a => a.ExamId == examId && a.StudentId == studentId))
            throw new ApiException(StatusCodes.Status403Forbidden, "This exam is not assigned to you.");

        await _submissions.FinalizeExpiredAsync(studentId: studentId, examId: examId);
        var row = await QueryFor(studentId).Where(x => x.ExamId == examId).FirstOrDefaultAsync();
        // An unpublished or missing result is never shown.
        return row is null
            ? throw new ApiException(StatusCodes.Status404NotFound, "Your result for this exam is not available yet.")
            : ToDto(row);
    }

    // ---------------------------------------------------------------- instructor

    public async Task<ResultsPublicationDto> SetPublishedAsync(int examId, int instructorId, bool publish)
    {
        var exam = await _db.Exams.FirstOrDefaultAsync(e => e.ExamId == examId && e.InstructorId == instructorId)
                   ?? throw new ApiException(StatusCodes.Status404NotFound, "Exam not found.");
        if (exam.Status != "Published")
            throw new ApiException(StatusCodes.Status409Conflict, "Only a published exam has results.");

        await _submissions.FinalizeExpiredAsync(examId: examId);
        var submitted = await _db.Attempts.CountAsync(a => a.ExamId == examId && a.SubmittedAt != null);

        if (publish)
        {
            var inProgress = await _db.Attempts.CountAsync(a => a.ExamId == examId && a.SubmittedAt == null);
            if (inProgress > 0)
                throw new ApiException(StatusCodes.Status409Conflict,
                    $"{inProgress} student{(inProgress == 1 ? " is" : "s are")} still taking this exam. Publish the results when everyone has finished.");
            if (submitted == 0)
                throw new ApiException(StatusCodes.Status409Conflict, "No student has submitted this exam yet.");
        }

        exam.IsResultsPublished = publish;
        await _db.SaveChangesAsync();
        return new ResultsPublicationDto { ExamId = examId, IsResultsPublished = publish, SubmittedCount = submitted };
    }

    // ---------------------------------------------------------------- helpers

    private IQueryable<ResultRow> QueryFor(int studentId) =>
        from r in _db.Results.AsNoTracking()
        join a in _db.Attempts.AsNoTracking() on r.AttemptId equals a.AttemptId
        join e in _db.Exams.AsNoTracking() on a.ExamId equals e.ExamId
        where a.StudentId == studentId && e.IsResultsPublished
        select new ResultRow
        {
            ExamId = e.ExamId,
            Title = e.Title,
            ObtainedMarks = r.ObtainedMarks,
            TotalMarks = r.TotalMarks,
            PassingMark = e.PassingMark,
            IsPassed = r.IsPassed,
            SubmittedAt = a.SubmittedAt,
            SubmissionType = a.SubmissionType
        };

    private static StudentResultDto ToDto(ResultRow r) => new()
    {
        ExamId = r.ExamId,
        Title = r.Title,
        ObtainedMarks = r.ObtainedMarks,
        TotalMarks = r.TotalMarks,
        PassingMark = r.PassingMark,
        IsPassed = r.IsPassed,
        SubmittedAt = r.SubmittedAt is null ? null : DateTime.SpecifyKind(r.SubmittedAt.Value, DateTimeKind.Utc),
        SubmissionType = r.SubmissionType
    };

    private class ResultRow
    {
        public int ExamId { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal ObtainedMarks { get; set; }
        public decimal TotalMarks { get; set; }
        public decimal PassingMark { get; set; }
        public bool IsPassed { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public string? SubmissionType { get; set; }
    }
}
