using System.ComponentModel.DataAnnotations;

namespace Oems.Api.Dtos;

public class OptionRequest
{
    [Required(ErrorMessage = "Option text is required.")]
    [StringLength(500, ErrorMessage = "Option text must be at most 500 characters.")]
    public string OptionText { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }
}

/// <summary>Body for adding or editing a question. The options are always sent as a complete list.</summary>
public class QuestionRequest
{
    [Required(ErrorMessage = "Question text is required.")]
    [StringLength(1000, ErrorMessage = "Question text must be at most 1000 characters.")]
    public string QuestionText { get; set; } = string.Empty;

    [Required(ErrorMessage = "Question type is required.")]
    [RegularExpression("^(MCQ|TrueFalse)$", ErrorMessage = "Question type must be MCQ or TrueFalse.")]
    public string QuestionType { get; set; } = "MCQ";

    [Range(typeof(decimal), "0.01", "100", ErrorMessage = "Marks must be above 0 and at most 100.")]
    public decimal Marks { get; set; } = 1;

    [Required(ErrorMessage = "Answer options are required.")]
    public List<OptionRequest> Options { get; set; } = new();
}

public class OptionDto
{
    public int OptionId { get; set; }
    public string OptionText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int DisplayOrder { get; set; }
}

/// <summary>A question with its answer key. Only instructors ever receive this shape.</summary>
public class QuestionDto
{
    public int QuestionId { get; set; }
    public int ExamId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string QuestionType { get; set; } = string.Empty;
    public decimal Marks { get; set; }
    public int DisplayOrder { get; set; }
    public List<OptionDto> Options { get; set; } = new();
}

public class ReorderQuestionsRequest
{
    [Required(ErrorMessage = "The list of question ids is required.")]
    public List<int> QuestionIds { get; set; } = new();
}
