using System.ComponentModel.DataAnnotations;

namespace Oems.Api.Dtos;

/// <summary>Body for creating or updating an exam. Times are sent as UTC (for example 2027-01-05T08:00:00Z).</summary>
public class ExamRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(150, ErrorMessage = "Title must be at most 150 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description must be at most 1000 characters.")]
    public string? Description { get; set; }

    [Range(1, 600, ErrorMessage = "Duration must be between 1 and 600 minutes.")]
    public int DurationMinutes { get; set; }

    [Required(ErrorMessage = "Start time is required.")]
    public DateTime? StartTime { get; set; }

    [Required(ErrorMessage = "Deadline is required.")]
    public DateTime? Deadline { get; set; }

    [Range(typeof(decimal), "0", "10000", ErrorMessage = "Passing mark cannot be negative.")]
    public decimal PassingMark { get; set; }
}

public class ExamDto
{
    public int ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime Deadline { get; set; }
    public decimal PassingMark { get; set; }

    /// <summary>Draft or Published (what is stored).</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Draft, Scheduled, Open or Closed (Status combined with the current time).</summary>
    public string Phase { get; set; } = string.Empty;

    public bool IsResultsPublished { get; set; }
    public int QuestionCount { get; set; }
    public decimal TotalMarks { get; set; }
    public int AssignedCount { get; set; }

    /// <summary>True once any student has started the exam; the exam can then no longer be changed or deleted.</summary>
    public bool HasAttempts { get; set; }
}

public class StudentDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string UserCode { get; set; } = string.Empty;
}

public class AssignedStudentDto : StudentDto
{
    public bool HasAttempt { get; set; }
}

public class AssignStudentsRequest
{
    [Required(ErrorMessage = "The list of students is required.")]
    public List<int> StudentIds { get; set; } = new();
}
