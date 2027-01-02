using Microsoft.EntityFrameworkCore;
using Oems.Api.Data;
using Oems.Api.Dtos;
using Oems.Api.Middleware;
using Oems.Api.Models;

namespace Oems.Api.Services;

public interface IMonitoringService
{
    Task<AttemptEventResultDto> RecordEventAsync(int attemptId, string eventType, int studentId);
    Task<ExamActivityDto> GetActivityAsync(int examId, int instructorId);
    Task<ExamReportDto> GetReportAsync(int examId, int instructorId);
}

/// <summary>Focus events (US-06), the instructor's monitor page (US-14) and the results report (US-15).</summary>
public class MonitoringService : IMonitoringService
{
    private const int MaxEvents = 300;

    private readonly OemsDbContext _db;
    private readonly IActivityLogger _log;
    private readonly ISubmissionService _submissions;

    public MonitoringService(OemsDbContext db, IActivityLogger log, ISubmissionService submissions)
    {
        _db = db;
        _log = log;
        _submissions = submissions;
    }

    // ---------------------------------------------------------------- US-06

    public async Task<AttemptEventResultDto> RecordEventAsync(int attemptId, string eventType, int studentId)
    {
        await _submissions.FinalizeExpiredAsync(studentId: studentId); // an attempt whose time is over counts as completed
        var attempt = await _db.Attempts.AsNoTracking().FirstOrDefaultAsync(a => a.AttemptId == attemptId && a.StudentId == studentId)
                      ?? throw new ApiException(StatusCodes.Status404NotFound, "Attempt not found.");

        // Events of a completed attempt are ignored: they must not be linked to it.
        if (attempt.SubmittedAt != null) return new AttemptEventResultDto { Recorded = false };

        await _log.LogAsync(studentId, eventType, attemptId);
        return new AttemptEventResultDto { Recorded = true };
    }

    // ---------------------------------------------------------------- US-14

    public async Task<ExamActivityDto> GetActivityAsync(int examId, int instructorId)
    {
        var exam = await FindResponsibleExamAsync(examId, instructorId);
        await _submissions.FinalizeExpiredAsync(examId: examId);

        var students = await (from a in _db.ExamAssignments.AsNoTracking()
                              join u in _db.Users.AsNoTracking() on a.StudentId equals u.UserId
                              where a.ExamId == examId
                              orderby u.FullName
                              select new { u.UserId, u.FullName, u.UserCode }).ToListAsync();
        var attempts = await _db.Attempts.AsNoTracking().Where(a => a.ExamId == examId).ToListAsync();
        var attemptIds = attempts.Select(a => a.AttemptId).ToList();

        var answered = await _db.Answers.AsNoTracking().Where(a => attemptIds.Contains(a.AttemptId))
            .GroupBy(a => a.AttemptId).Select(g => new { AttemptId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.AttemptId, x => x.Count);
        var focusLost = await _db.ActivityLogs.AsNoTracking()
            .Where(l => l.AttemptId != null && attemptIds.Contains(l.AttemptId.Value) && l.ActivityType == "FocusLost")
            .GroupBy(l => l.AttemptId!.Value).Select(g => new { AttemptId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.AttemptId, x => x.Count);

        var events = await (from l in _db.ActivityLogs.AsNoTracking()
                            join u in _db.Users.AsNoTracking() on l.UserId equals u.UserId
                            where l.AttemptId != null && attemptIds.Contains(l.AttemptId.Value)
                            orderby l.OccurredAt descending, l.ActivityLogId descending
                            select new { l.OccurredAt, l.UserId, u.FullName, l.ActivityType, l.Details })
                           .Take(MaxEvents).ToListAsync();

        return new ExamActivityDto
        {
            ExamId = exam.ExamId,
            Title = exam.Title,
            QuestionCount = await _db.Questions.CountAsync(q => q.ExamId == examId),
            Students = students.Select(s =>
            {
                var attempt = attempts.FirstOrDefault(a => a.StudentId == s.UserId);
                return new StudentActivityDto
                {
                    UserId = s.UserId,
                    FullName = s.FullName,
                    UserCode = s.UserCode,
                    Status = attempt is null ? "NotStarted" : attempt.SubmittedAt != null ? "Submitted" : "InProgress",
                    StartedAt = attempt is null ? null : Utc(attempt.StartedAt),
                    SubmittedAt = attempt?.SubmittedAt is null ? null : Utc(attempt.SubmittedAt.Value),
                    SubmissionType = attempt?.SubmissionType,
                    AnsweredCount = attempt is not null && answered.TryGetValue(attempt.AttemptId, out var n) ? n : 0,
                    FocusLostCount = attempt is not null && focusLost.TryGetValue(attempt.AttemptId, out var f) ? f : 0
                };
            }).ToList(),
            Events = events.Select(e => new ActivityEventDto
            {
                OccurredAt = Utc(e.OccurredAt),
                UserId = e.UserId,
                StudentName = e.FullName,
                ActivityType = e.ActivityType,
                Details = e.Details
            }).ToList()
        };
    }

    // ---------------------------------------------------------------- US-15

    public async Task<ExamReportDto> GetReportAsync(int examId, int instructorId)
    {
        var exam = await FindResponsibleExamAsync(examId, instructorId);
        await _submissions.FinalizeExpiredAsync(examId: examId);

        var assigned = await _db.ExamAssignments.CountAsync(a => a.ExamId == examId);
        var rows = await (from r in _db.Results.AsNoTracking()
                          join a in _db.Attempts.AsNoTracking() on r.AttemptId equals a.AttemptId
                          join u in _db.Users.AsNoTracking() on a.StudentId equals u.UserId
                          where a.ExamId == examId
                          orderby u.UserCode
                          select new { u.UserId, u.UserCode, u.FullName, r.ObtainedMarks, r.TotalMarks, r.IsPassed, a.SubmittedAt, a.SubmissionType })
                         .ToListAsync();

        var report = new ExamReportDto
        {
            ExamId = exam.ExamId,
            Title = exam.Title,
            PassingMark = exam.PassingMark,
            IsResultsPublished = exam.IsResultsPublished,
            GeneratedAt = DateTime.UtcNow,
            HasResults = rows.Count > 0,
            Summary = new ReportSummaryDto { AssignedCount = assigned, SubmittedCount = rows.Count, NotSubmittedCount = Math.Max(0, assigned - rows.Count) }
        };

        if (rows.Count == 0)
        {
            report.Message = "No student has submitted this exam yet, so there are no results to report.";
            return report;
        }

        report.Rows = rows.Select(r => new ReportRowDto
        {
            UserId = r.UserId,
            UserCode = r.UserCode,
            FullName = r.FullName,
            ObtainedMarks = r.ObtainedMarks,
            TotalMarks = r.TotalMarks,
            Percentage = r.TotalMarks > 0 ? Math.Round(r.ObtainedMarks / r.TotalMarks * 100, 1) : 0,
            IsPassed = r.IsPassed,
            SubmittedAt = r.SubmittedAt is null ? null : Utc(r.SubmittedAt.Value),
            SubmissionType = r.SubmissionType
        }).ToList();

        var passed = rows.Count(r => r.IsPassed);
        report.Summary.PassedCount = passed;
        report.Summary.FailedCount = rows.Count - passed;
        report.Summary.TotalMarks = rows.Max(r => r.TotalMarks);
        report.Summary.AverageMarks = Math.Round(rows.Average(r => r.ObtainedMarks), 2);
        report.Summary.HighestMarks = rows.Max(r => r.ObtainedMarks);
        report.Summary.LowestMarks = rows.Min(r => r.ObtainedMarks);
        report.Summary.PassRate = Math.Round((decimal)passed / rows.Count * 100, 1);
        return report;
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>404 when the exam does not exist; 403 when another instructor is responsible for it.</summary>
    private async Task<Exam> FindResponsibleExamAsync(int examId, int instructorId)
    {
        var exam = await _db.Exams.AsNoTracking().FirstOrDefaultAsync(e => e.ExamId == examId)
                   ?? throw new ApiException(StatusCodes.Status404NotFound, "Exam not found.");
        if (exam.InstructorId != instructorId)
            throw new ApiException(StatusCodes.Status403Forbidden, "You are not responsible for this exam.");
        return exam;
    }

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
