using Oems.Api.Data;
using Oems.Api.Models;

namespace Oems.Api.Services;

public interface IActivityLogger
{
    Task LogAsync(int userId, string activityType, int? attemptId = null, string? details = null);
}

/// <summary>Writes audit rows (login, exam started, focus lost, account changes ...) to ActivityLog.</summary>
public class ActivityLogger : IActivityLogger
{
    private readonly OemsDbContext _db;

    public ActivityLogger(OemsDbContext db) => _db = db;

    public async Task LogAsync(int userId, string activityType, int? attemptId = null, string? details = null)
    {
        _db.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            ActivityType = activityType,
            AttemptId = attemptId,
            Details = details,
            OccurredAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
