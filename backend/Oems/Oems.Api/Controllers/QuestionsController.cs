using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oems.Api.Dtos;
using Oems.Api.Extensions;
using Oems.Api.Services;

namespace Oems.Api.Controllers;

/// <summary>Questions and answer keys of an exam, for the instructor who owns it (US-12).</summary>
[ApiController]
[Route("api/exams/{examId:int}/questions")]
[Authorize(Roles = "Instructor")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
public class QuestionsController : ControllerBase
{
    private readonly IQuestionService _questions;

    public QuestionsController(IQuestionService questions) => _questions = questions;

    /// <summary>All questions of the exam in display order, with options and the correct answer.</summary>
    [HttpGet]
    public async Task<ActionResult<List<QuestionDto>>> List(int examId) =>
        Ok(await _questions.ListAsync(examId, User.GetUserId()));

    /// <summary>Adds a question at the end of the exam.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(QuestionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<QuestionDto>> Add(int examId, [FromBody] QuestionRequest request)
    {
        var created = await _questions.AddAsync(examId, request, User.GetUserId());
        return Created($"/api/exams/{examId}/questions/{created.QuestionId}", created);
    }

    /// <summary>Replaces the text, type, marks and options of a question.</summary>
    [HttpPut("{questionId:int}")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<QuestionDto>> Update(int examId, int questionId, [FromBody] QuestionRequest request) =>
        Ok(await _questions.UpdateAsync(examId, questionId, request, User.GetUserId()));

    /// <summary>Deletes a question and its options. Refused while the exam is open or has attempts.</summary>
    [HttpDelete("{questionId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int examId, int questionId)
    {
        await _questions.DeleteAsync(examId, questionId, User.GetUserId());
        return NoContent();
    }

    /// <summary>Sets the order of the questions. The list must contain every question id of the exam once.</summary>
    [HttpPut("order")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<List<QuestionDto>>> Reorder(int examId, [FromBody] ReorderQuestionsRequest request) =>
        Ok(await _questions.ReorderAsync(examId, request.QuestionIds, User.GetUserId()));
}
