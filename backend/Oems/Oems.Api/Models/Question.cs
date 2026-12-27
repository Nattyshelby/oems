namespace Oems.Api.Models;

public class Question
{
    public int QuestionId { get; set; }
    public int ExamId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string QuestionType { get; set; } = "MCQ";      // MCQ or TrueFalse
    public decimal Marks { get; set; } = 1;
    public int DisplayOrder { get; set; }

    public Exam Exam { get; set; } = null!;
    public List<QuestionOption> Options { get; set; } = new();
}
