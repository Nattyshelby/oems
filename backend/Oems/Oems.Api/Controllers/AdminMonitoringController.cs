using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oems.Api.Dtos;
using Oems.Api.Services;

namespace Oems.Api.Controllers;

/// <summary>System monitoring for administrators: summary, activity log and error log (US-20).</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Administrator")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class AdminMonitoringController : ControllerBase
{
    private readonly IAdminMonitoringService _admin;

    public AdminMonitoringController(IAdminMonitoringService admin) => _admin = admin;

    /// <summary>Counts for the dashboard: users, exams, attempts and the last 24 hours.</summary>
    [HttpGet("summary")]
    public async Task<ActionResult<SystemSummaryDto>> Summary() => Ok(await _admin.GetSummaryAsync());

    /// <summary>Activity records, newest first. Filter by type (for example Login, ExamSubmitted, FocusLost), text and dates (UTC).</summary>
    [HttpGet("activity-log")]
    public async Task<ActionResult<PagedResult<ActivityLogDto>>> ActivityLog(
        [FromQuery] string? type, [FromQuery] string? search, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await _admin.ListActivityAsync(type, search, from, to, page, pageSize));

    /// <summary>Application errors, newest first.</summary>
    [HttpGet("error-log")]
    public async Task<ActionResult<PagedResult<ErrorLogDto>>> ErrorLog(
        [FromQuery] string? search, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await _admin.ListErrorsAsync(search, from, to, page, pageSize));

    /// <summary>One error with its stack trace.</summary>
    [HttpGet("error-log/{id:int}")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ErrorLogDetailDto>> ErrorDetail(int id) => Ok(await _admin.GetErrorAsync(id));
}
