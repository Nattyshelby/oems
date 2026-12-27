namespace Oems.Api.Models;

/// <summary>One student's single attempt at an assigned exam.</summary>
public class Attempt
{
    public int AttemptId { get; set; }
    public int ExamId { get; set; }
    public int StudentId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAt { get; set; }
    public string? SubmissionType { get; set; }             // Manual or Automatic; null while in progress

    public Exam Exam { get; set; } = null!;
    public User Student { get; set; } = null!;
    public List<Answer> Answers { get; set; } = new();
    public Result? Result { get; set; }
}
