using System.ComponentModel.DataAnnotations;

namespace Oems.Api.Dtos;

/// <summary>An exam as a student sees it. It never contains answers.</summary>
public class StudentExamDto
{
    public int ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime Deadline { get; set; }
    public int QuestionCount { get; set; }
    public decimal TotalMarks { get; set; }

    /// <summary>Scheduled, Open, InProgress, Submitted or Closed.</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Set once the student has started the exam.</summary>
    public int? AttemptId { get; set; }
}

/// <summary>A question for the student: the options have no "correct" flag.</summary>
public class StudentOptionDto
{
    public int OptionId { get; set; }
    public string OptionText { get; set; } = string.Empty;
}

public class StudentQuestionDto
{
    public int QuestionId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string QuestionType { get; set; } = string.Empty;
    public decimal Marks { get; set; }
    public List<StudentOptionDto> Options { get; set; } = new();
}

public class SavedAnswerDto
{
    public int QuestionId { get; set; }
    public int SelectedOptionId { get; set; }
    public DateTime SavedAt { get; set; }
}

/// <summary>Everything the exam page needs: questions, saved answers and the server clock for the countdown.</summary>
public class AttemptDto
{
    public int AttemptId { get; set; }
    public int ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }

    /// <summary>The earlier of start + duration and the deadline.</summary>
    public DateTime EndsAt { get; set; }

    /// <summary>The server's clock, so the browser can correct for a wrong local clock.</summary>
    public DateTime ServerTime { get; set; }

    public bool IsSubmitted { get; set; }
    public DateTime? SubmittedAt { get; set; }

    /// <summary>Empty once the attempt is submitted.</summary>
    public List<StudentQuestionDto> Questions { get; set; } = new();
    public List<SavedAnswerDto> Answers { get; set; } = new();
}

public class SaveAnswerRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Select an option.")]
    public int SelectedOptionId { get; set; }
}
