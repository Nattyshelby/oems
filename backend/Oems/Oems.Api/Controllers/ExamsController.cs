using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oems.Api.Dtos;
using Oems.Api.Extensions;
using Oems.Api.Services;

namespace Oems.Api.Controllers;

/// <summary>Exam setup for instructors: create, schedule, publish and assign (US-11, US-13).</summary>
[ApiController]
[Route("api/exams")]
[Authorize(Roles = "Instructor")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class ExamsController : ControllerBase
{
    private readonly IExamService _exams;

    public ExamsController(IExamService exams) => _exams = exams;

    /// <summary>The logged-in instructor's exams, with question, mark and student counts.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ExamDto>>> List() => Ok(await _exams.ListAsync(User.GetUserId()));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamDto>> Get(int id) => Ok(await _exams.GetAsync(id, User.GetUserId()));

    /// <summary>Creates a draft exam. Add questions with the questions endpoints, then publish.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ExamDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ExamDto>> Create([FromBody] ExamRequest request)
    {
        var created = await _exams.CreateAsync(request, User.GetUserId());
        return CreatedAtAction(nameof(Get), new { id = created.ExamId }, created);
    }

    /// <summary>Changes an exam that no student has started yet.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExamDto>> Update(int id, [FromBody] ExamRequest request) =>
        Ok(await _exams.UpdateAsync(id, request, User.GetUserId()));

    /// <summary>Deletes an exam that no student has started yet, together with its questions.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        await _exams.DeleteAsync(id, User.GetUserId());
        return NoContent();
    }

    /// <summary>Makes the exam available to its assigned students on the scheduled dates.</summary>
    [HttpPost("{id:int}/publish")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExamDto>> Publish(int id) => Ok(await _exams.PublishAsync(id, User.GetUserId()));

    /// <summary>Active students, for the picker on the exam page. Optional search by name, ID or username.</summary>
    [HttpGet("students")]
    public async Task<ActionResult<List<StudentDto>>> Students([FromQuery] string? search) =>
        Ok(await _exams.SearchStudentsAsync(search));

    [HttpGet("{id:int}/assignments")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<AssignedStudentDto>>> GetAssignments(int id) =>
        Ok(await _exams.GetAssignmentsAsync(id, User.GetUserId()));

    /// <summary>Sets the complete list of students who may take the exam (adds and removes as needed).</summary>
    [HttpPut("{id:int}/assignments")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<List<AssignedStudentDto>>> SetAssignments(int id, [FromBody] AssignStudentsRequest request) =>
        Ok(await _exams.SetAssignmentsAsync(id, request.StudentIds, User.GetUserId()));
}
