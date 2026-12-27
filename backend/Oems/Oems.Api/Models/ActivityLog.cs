namespace Oems.Api.Models;

public class ActivityLog
{
    public int ActivityLogId { get; set; }
    public int UserId { get; set; }
    public int? AttemptId { get; set; }
    public string ActivityType { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
}
