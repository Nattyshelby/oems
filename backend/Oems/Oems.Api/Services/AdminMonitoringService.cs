using Microsoft.EntityFrameworkCore;
using Oems.Api.Data;
using Oems.Api.Dtos;
using Oems.Api.Middleware;

namespace Oems.Api.Services;

public interface IAdminMonitoringService
{
    Task<SystemSummaryDto> GetSummaryAsync();
    Task<PagedResult<ActivityLogDto>> ListActivityAsync(string? type, string? search, DateTime? from, DateTime? to, int page, int pageSize);
    Task<PagedResult<ErrorLogDto>> ListErrorsAsync(string? search, DateTime? from, DateTime? to, int page, int pageSize);
    Task<ErrorLogDetailDto> GetErrorAsync(int id);
}

/// <summary>System-wide summaries and the activity and error logs for administrators (US-20).</summary>
public class AdminMonitoringService : IAdminMonitoringService
{
    private readonly OemsDbContext _db;
    private readonly ISubmissionService _submissions;

    public AdminMonitoringService(OemsDbContext db, ISubmissionService submissions)
    {
        _db = db;
        _submissions = submissions;
    }

    public async Task<SystemSummaryDto> GetSummaryAsync()
    {
        await _submissions.FinalizeExpiredAsync(); // so "in progress" only counts attempts that are really running
        var since = DateTime.UtcNow.AddHours(-24);
        return new SystemSummaryDto
        {
            TotalUsers = await _db.Users.CountAsync(),
            ActiveUsers = await _db.Users.CountAsync(u => u.IsActive),
            TotalExams = await _db.Exams.CountAsync(),
            PublishedExams = await _db.Exams.CountAsync(e => e.Status == "Published"),
            TotalAttempts = await _db.Attempts.CountAsync(),
            AttemptsInProgress = await _db.Attempts.CountAsync(a => a.SubmittedAt == null),
            AttemptsSubmitted = await _db.Attempts.CountAsync(a => a.SubmittedAt != null),
            LoginsLast24Hours = await _db.ActivityLogs.CountAsync(l => l.ActivityType == "Login" && l.OccurredAt >= since),
            FocusLostLast24Hours = await _db.ActivityLogs.CountAsync(l => l.ActivityType == "FocusLost" && l.OccurredAt >= since),
            ErrorsLast24Hours = await _db.ErrorLogs.CountAsync(e => e.OccurredAt >= since)
        };
    }

    public async Task<PagedResult<ActivityLogDto>> ListActivityAsync(string? type, string? search, DateTime? from, DateTime? to, int page, int pageSize)
    {
        (page, pageSize) = Clamp(page, pageSize);
        var query = from l in _db.ActivityLogs.AsNoTracking()
                    join u in _db.Users.AsNoTracking() on l.UserId equals u.UserId
                    select new { Log = l, User = u };

        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(x => x.Log.ActivityType == type);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(x => x.User.Username.Contains(s) || x.User.FullName.Contains(s) || (x.Log.Details != null && x.Log.Details.Contains(s)));
        }
        if (from != null) query = query.Where(x => x.Log.OccurredAt >= ExamRules.ToUtc(from.Value));
        if (to != null) query = query.Where(x => x.Log.OccurredAt <= ExamRules.ToUtc(to.Value));

        var total = await query.CountAsync();
        var rows = await query.OrderByDescending(x => x.Log.OccurredAt).ThenByDescending(x => x.Log.ActivityLogId)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResult<ActivityLogDto>
        {
            Total = total, Page = page, PageSize = pageSize,
            Items = rows.Select(x => new ActivityLogDto
            {
                ActivityLogId = x.Log.ActivityLogId,
                OccurredAt = DateTime.SpecifyKind(x.Log.OccurredAt, DateTimeKind.Utc),
                UserId = x.Log.UserId,
                Username = x.User.Username,
                FullName = x.User.FullName,
                ActivityType = x.Log.ActivityType,
                AttemptId = x.Log.AttemptId,
                Details = x.Log.Details
            }).ToList()
        };
    }

    public async Task<PagedResult<ErrorLogDto>> ListErrorsAsync(string? search, DateTime? from, DateTime? to, int page, int pageSize)
    {
        (page, pageSize) = Clamp(page, pageSize);
        var query = _db.ErrorLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(e => e.Source.Contains(s) || e.ErrorMessage.Contains(s));
        }
        if (from != null) query = query.Where(e => e.OccurredAt >= ExamRules.ToUtc(from.Value));
        if (to != null) query = query.Where(e => e.OccurredAt <= ExamRules.ToUtc(to.Value));

        var total = await query.CountAsync();
        var rows = await query.OrderByDescending(e => e.OccurredAt).ThenByDescending(e => e.ErrorLogId)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResult<ErrorLogDto>
        {
            Total = total, Page = page, PageSize = pageSize,
            Items = rows.Select(e => new ErrorLogDto
            {
                ErrorLogId = e.ErrorLogId,
                OccurredAt = DateTime.SpecifyKind(e.OccurredAt, DateTimeKind.Utc),
                UserId = e.UserId,
                Source = e.Source,
                ErrorMessage = e.ErrorMessage
            }).ToList()
        };
    }

    public async Task<ErrorLogDetailDto> GetErrorAsync(int id)
    {
        var e = await _db.ErrorLogs.AsNoTracking().FirstOrDefaultAsync(x => x.ErrorLogId == id)
                ?? throw new ApiException(StatusCodes.Status404NotFound, "Error log entry not found.");
        return new ErrorLogDetailDto
        {
            ErrorLogId = e.ErrorLogId,
            OccurredAt = DateTime.SpecifyKind(e.OccurredAt, DateTimeKind.Utc),
            UserId = e.UserId,
            Source = e.Source,
            ErrorMessage = e.ErrorMessage,
            StackTrace = e.StackTrace
        };
    }

    private static (int Page, int PageSize) Clamp(int page, int pageSize) =>
        (Math.Max(1, page), Math.Clamp(pageSize, 1, 100));
}
