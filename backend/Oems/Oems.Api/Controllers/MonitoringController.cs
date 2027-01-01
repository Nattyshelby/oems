using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oems.Api.Dtos;
using Oems.Api.Extensions;
using Oems.Api.Services;

namespace Oems.Api.Controllers;

/// <summary>Focus events from the exam page (US-06), the monitor page (US-14) and the report (US-15).</summary>
[ApiController]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class MonitoringController : ControllerBase
{
    private readonly IMonitoringService _monitoring;

    public MonitoringController(IMonitoringService monitoring) => _monitoring = monitoring;

    /// <summary>Records FocusLost or FocusRegained for the student's own attempt. Events of a submitted attempt are ignored.</summary>
    [HttpPost("api/attempts/{attemptId:int}/events")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttemptEventResultDto>> RecordEvent(int attemptId, [FromBody] AttemptEventRequest request) =>
        Ok(await _monitoring.RecordEventAsync(attemptId, request.EventType, User.GetUserId()));

    /// <summary>Every assigned student's status and focus-loss count, plus the latest events. 403 for another instructor's exam.</summary>
    [HttpGet("api/exams/{examId:int}/activity")]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamActivityDto>> Activity(int examId) =>
        Ok(await _monitoring.GetActivityAsync(examId, User.GetUserId()));

    /// <summary>Scores, pass/fail and summary statistics of the submitted attempts. Has a message when nothing is submitted.</summary>
    [HttpGet("api/exams/{examId:int}/report")]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamReportDto>> Report(int examId) =>
        Ok(await _monitoring.GetReportAsync(examId, User.GetUserId()));
}
