namespace Oems.Api.Models;

public class Result
{
    public int ResultId { get; set; }
    public int AttemptId { get; set; }
    public decimal ObtainedMarks { get; set; }
    public decimal TotalMarks { get; set; }
    public bool IsPassed { get; set; }
    public DateTime GradedAt { get; set; } = DateTime.UtcNow;

    public Attempt Attempt { get; set; } = null!;
}
