namespace Oems.Api.Models;

public class Exam
{
    public int ExamId { get; set; }
    public int InstructorId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime Deadline { get; set; }
    public decimal PassingMark { get; set; }
    public string Status { get; set; } = "Draft";          // Draft or Published
    public bool IsResultsPublished { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User Instructor { get; set; } = null!;
    public List<Question> Questions { get; set; } = new();
    public List<ExamAssignment> Assignments { get; set; } = new();
}
