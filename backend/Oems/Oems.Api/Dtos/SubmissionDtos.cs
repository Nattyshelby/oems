namespace Oems.Api.Dtos;

/// <summary>The state of an attempt after submission (page S5). It never contains a score.</summary>
public class SubmissionDto
{
    public int AttemptId { get; set; }
    public int ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsSubmitted { get; set; }
    public DateTime? SubmittedAt { get; set; }

    /// <summary>Manual or Automatic; null while the attempt is in progress.</summary>
    public string? SubmissionType { get; set; }

    public int AnsweredCount { get; set; }
    public int QuestionCount { get; set; }
}

/// <summary>A published result, as the student sees it (page S6).</summary>
public class StudentResultDto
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

public class ResultsPublicationDto
{
    public int ExamId { get; set; }
    public bool IsResultsPublished { get; set; }
    public int SubmittedCount { get; set; }
}
