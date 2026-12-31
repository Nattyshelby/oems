using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oems.Api.Dtos;
using Oems.Api.Extensions;
using Oems.Api.Services;

namespace Oems.Api.Controllers;

/// <summary>Submitting an attempt (US-07, US-08). Students only; the attempt must be the student's own.</summary>
[ApiController]
[Route("api/attempts/{attemptId:int}")]
[Authorize(Roles = "Student")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
public class SubmissionController : ControllerBase
{
    private readonly ISubmissionService _submissions;

    public SubmissionController(ISubmissionService submissions) => _submissions = submissions;

    /// <summary>Submits the attempt (Manual) and grades it. Calling it again returns the same submission.</summary>
    [HttpPost("submit")]
    public async Task<ActionResult<SubmissionDto>> Submit(int attemptId) =>
        Ok(await _submissions.SubmitAsync(attemptId, User.GetUserId()));

    /// <summary>Called by the exam page when the countdown reaches zero. 409 if the time is not over yet.</summary>
    [HttpPost("auto-submit")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionDto>> AutoSubmit(int attemptId) =>
        Ok(await _submissions.AutoSubmitAsync(attemptId, User.GetUserId()));

    /// <summary>Submission state for the "Submitted" page. Contains no score.</summary>
    [HttpGet("submission")]
    public async Task<ActionResult<SubmissionDto>> Get(int attemptId) =>
        Ok(await _submissions.GetAsync(attemptId, User.GetUserId()));
}
