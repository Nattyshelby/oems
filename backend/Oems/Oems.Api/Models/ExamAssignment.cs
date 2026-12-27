namespace Oems.Api.Models;

/// <summary>Associating table: which students may take which exam (composite key ExamId + StudentId).</summary>
public class ExamAssignment
{
    public int ExamId { get; set; }
    public int StudentId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public Exam Exam { get; set; } = null!;
    public User Student { get; set; } = null!;
}
