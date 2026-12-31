namespace Oems.Api.Services;

/// <summary>One question of an attempt, ready to be graded.</summary>
public record GradedQuestion(decimal Marks, int? CorrectOptionId, int? SelectedOptionId);

public record GradeResult(decimal ObtainedMarks, decimal TotalMarks, bool IsPassed);

/// <summary>
/// The grading rule (US-16), kept free of database code so it can be unit-tested.
/// A correct answer earns the question's marks. A wrong or missing answer earns 0.
/// The student passes when the obtained marks reach the exam's passing mark.
/// </summary>
public static class GradingCalculator
{
    public static GradeResult Calculate(IEnumerable<GradedQuestion> questions, decimal passingMark)
    {
        decimal obtained = 0, total = 0;
        foreach (var q in questions)
        {
            total += q.Marks;
            if (q.SelectedOptionId is not null && q.SelectedOptionId == q.CorrectOptionId)
                obtained += q.Marks;
        }
        return new GradeResult(obtained, total, obtained >= passingMark);
    }
}
