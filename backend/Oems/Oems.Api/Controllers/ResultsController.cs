using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oems.Api.Dtos;
using Oems.Api.Extensions;
using Oems.Api.Services;

namespace Oems.Api.Controllers;

/// <summary>Results: students read their own published results (US-09); instructors publish them per exam.</summary>
[ApiController]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class ResultsController : ControllerBase
{
    private readonly IResultService _results;

    public ResultsController(IResultService results) => _results = results;

    /// <summary>The logged-in student's own published results.</summary>
    [HttpGet("api/student/results")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<List<StudentResultDto>>> List() => Ok(await _results.ListForStudentAsync(User.GetUserId()));

    /// <summary>One own result. 404 while it is not graded or published; 403 for an exam assigned to someone else.</summary>
    [HttpGet("api/student/results/{examId:int}")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentResultDto>> Get(int examId) => Ok(await _results.GetForStudentAsync(examId, User.GetUserId()));

    /// <summary>Makes the results of the exam visible to the students. Refused while someone is still taking it.</summary>
    [HttpPost("api/exams/{examId:int}/results/publish")]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ResultsPublicationDto>> Publish(int examId) =>
        Ok(await _results.SetPublishedAsync(examId, User.GetUserId(), publish: true));

    /// <summary>Hides the results again.</summary>
    [HttpPost("api/exams/{examId:int}/results/unpublish")]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResultsPublicationDto>> Unpublish(int examId) =>
        Ok(await _results.SetPublishedAsync(examId, User.GetUserId(), publish: false));
}
