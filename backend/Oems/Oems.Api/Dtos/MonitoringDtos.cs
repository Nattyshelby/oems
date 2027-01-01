using System.ComponentModel.DataAnnotations;

namespace Oems.Api.Dtos;

// ---------------------------------------------------------------- US-06: focus events

public class AttemptEventRequest
{
    [Required(ErrorMessage = "Event type is required.")]
    [RegularExpression("^(FocusLost|FocusRegained)$", ErrorMessage = "Event type must be FocusLost or FocusRegained.")]
    public string EventType { get; set; } = string.Empty;
}

public class AttemptEventResultDto
{
    /// <summary>False when the attempt is already submitted: such events are ignored.</summary>
    public bool Recorded { get; set; }
}

// ---------------------------------------------------------------- US-14: monitor an exam

public class StudentActivityDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string UserCode { get; set; } = string.Empty;

    /// <summary>NotStarted, InProgress or Submitted.</summary>
    public string Status { get; set; } = string.Empty;

    public DateTime? StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }

    /// <summary>Manual or Automatic once submitted.</summary>
    public string? SubmissionType { get; set; }

    public int AnsweredCount { get; set; }
    public int FocusLostCount { get; set; }
}

public class ActivityEventDto
{
    public DateTime OccurredAt { get; set; }
    public int UserId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string ActivityType { get; set; } = string.Empty;
    public string? Details { get; set; }
}

public class ExamActivityDto
{
    public int ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int QuestionCount { get; set; }
    public List<StudentActivityDto> Students { get; set; } = new();

    /// <summary>The latest events (started, submitted, focus lost and regained), newest first.</summary>
    public List<ActivityEventDto> Events { get; set; } = new();
}

// ---------------------------------------------------------------- US-15: results and report

public class ReportRowDto
{
    public int UserId { get; set; }
    public string UserCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public decimal ObtainedMarks { get; set; }
    public decimal TotalMarks { get; set; }
    public decimal Percentage { get; set; }
    public bool IsPassed { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public string? SubmissionType { get; set; }
}

public class ReportSummaryDto
{
    public int AssignedCount { get; set; }
    public int SubmittedCount { get; set; }
    public int NotSubmittedCount { get; set; }
    public int PassedCount { get; set; }
    public int FailedCount { get; set; }
    public decimal TotalMarks { get; set; }
    public decimal AverageMarks { get; set; }
    public decimal HighestMarks { get; set; }
    public decimal LowestMarks { get; set; }

    /// <summary>Percent of submitted students who passed, with one decimal.</summary>
    public decimal PassRate { get; set; }
}

public class ExamReportDto
{
    public int ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal PassingMark { get; set; }
    public bool IsResultsPublished { get; set; }
    public DateTime GeneratedAt { get; set; }
    public bool HasResults { get; set; }

    /// <summary>Set when there is nothing to report yet.</summary>
    public string? Message { get; set; }

    public ReportSummaryDto Summary { get; set; } = new();
    public List<ReportRowDto> Rows { get; set; } = new();
}

// ---------------------------------------------------------------- US-20: administrator

public class SystemSummaryDto
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int TotalExams { get; set; }
    public int PublishedExams { get; set; }
    public int TotalAttempts { get; set; }
    public int AttemptsInProgress { get; set; }
    public int AttemptsSubmitted { get; set; }
    public int LoginsLast24Hours { get; set; }
    public int FocusLostLast24Hours { get; set; }
    public int ErrorsLast24Hours { get; set; }
}

public class ActivityLogDto
{
    public int ActivityLogId { get; set; }
    public DateTime OccurredAt { get; set; }
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string ActivityType { get; set; } = string.Empty;
    public int? AttemptId { get; set; }
    public string? Details { get; set; }
}

public class ErrorLogDto
{
    public int ErrorLogId { get; set; }
    public DateTime OccurredAt { get; set; }
    public int? UserId { get; set; }
    public string Source { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}

public class ErrorLogDetailDto : ErrorLogDto
{
    public string? StackTrace { get; set; }
}
