using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oems.Api.Dtos;
using Oems.Api.Extensions;
using Oems.Api.Services;

namespace Oems.Api.Controllers;

/// <summary>Student side of an exam: list, start, read, answer (US-02 to US-05). Students only.</summary>
[ApiController]
[Authorize(Roles = "Student")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class StudentExamsController : ControllerBase
{
    private readonly IStudentExamService _service;

    public StudentExamsController(IStudentExamService service) => _service = service;

    /// <summary>Exams assigned to the logged-in student, each with a status (Scheduled, Open, InProgress, Submitted, Closed).</summary>
    [HttpGet("api/student/exams")]
    public async Task<ActionResult<List<StudentExamDto>>> List() => Ok(await _service.ListAsync(User.GetUserId()));

    /// <summary>One assigned exam, for the instructions page. 403 when assigned to someone else.</summary>
    [HttpGet("api/student/exams/{examId:int}")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentExamDto>> Get(int examId) => Ok(await _service.GetAsync(examId, User.GetUserId()));

    /// <summary>Starts the student's single attempt. 409 if one exists; 403 if not assigned, not started yet or past the deadline.</summary>
    [HttpPost("api/exams/{examId:int}/attempts")]
    [ProducesResponseType(typeof(AttemptDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttemptDto>> Start(int examId)
    {
        var attempt = await _service.StartAsync(examId, User.GetUserId());
        return Created($"/api/attempts/{attempt.AttemptId}", attempt);
    }

    /// <summary>The attempt with its questions (no answer key), saved answers, end time and the server clock.</summary>
    [HttpGet("api/attempts/{attemptId:int}")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttemptDto>> GetAttempt(int attemptId) =>
        Ok(await _service.GetAttemptAsync(attemptId, User.GetUserId()));

    /// <summary>Saves or changes the selected option of a question. Refused once submitted or when time is over.</summary>
    [HttpPut("api/attempts/{attemptId:int}/answers/{questionId:int}")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SavedAnswerDto>> SaveAnswer(int attemptId, int questionId, [FromBody] SaveAnswerRequest request) =>
        Ok(await _service.SaveAnswerAsync(attemptId, questionId, request.SelectedOptionId, User.GetUserId()));
}
