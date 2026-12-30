using Oems.Api.Models;

namespace Oems.Api.Services;

/// <summary>
/// Rules about exam time that several workstreams need (exam list, starting an attempt, monitoring).
/// Keep them here so everyone uses the same definition of "open".
/// </summary>
public static class ExamRules
{
    public const string Draft = "Draft";
    public const string Scheduled = "Scheduled"; // published, start time not reached
    public const string Open = "Open";           // published, between start time and deadline
    public const string Closed = "Closed";       // published, deadline passed

    public static string GetPhase(string status, DateTime startTime, DateTime deadline, DateTime utcNow)
    {
        if (status != "Published") return Draft;
        if (utcNow < startTime) return Scheduled;
        if (utcNow <= deadline) return Open;
        return Closed;
    }

    public static string GetPhase(Exam exam, DateTime utcNow) =>
        GetPhase(exam.Status, exam.StartTime, exam.Deadline, utcNow);

    /// <summary>All times are stored in UTC. A value without a time zone is treated as UTC.</summary>
    public static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
