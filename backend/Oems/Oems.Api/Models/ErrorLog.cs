namespace Oems.Api.Models;

public class ErrorLog
{
    public int ErrorLogId { get; set; }
    public int? UserId { get; set; }
    public string Source { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string? StackTrace { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
