namespace Oems.Api.Models;

/// <summary>The option currently selected for a question in an attempt (composite key AttemptId + QuestionId).</summary>
public class Answer
{
    public int AttemptId { get; set; }
    public int QuestionId { get; set; }
    public int SelectedOptionId { get; set; }
    public DateTime SavedAt { get; set; } = DateTime.UtcNow;

    public Attempt Attempt { get; set; } = null!;
    public Question Question { get; set; } = null!;
}
