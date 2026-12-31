using Oems.Api.Services;
using Xunit;

namespace Oems.Tests;

public class GradingCalculatorTests
{
    // Question 1: correct option 10, 2 marks. Question 2: correct option 20, 3 marks.
    private static GradedQuestion Q1(int? selected) => new(2m, 10, selected);
    private static GradedQuestion Q2(int? selected) => new(3m, 20, selected);

    [Fact]
    public void All_correct_gets_full_marks_and_passes()
    {
        var r = GradingCalculator.Calculate(new[] { Q1(10), Q2(20) }, passingMark: 3m);
        Assert.Equal(5m, r.ObtainedMarks);
        Assert.Equal(5m, r.TotalMarks);
        Assert.True(r.IsPassed);
    }

    [Fact]
    public void Wrong_answer_gets_zero_for_that_question()
    {
        var r = GradingCalculator.Calculate(new[] { Q1(11), Q2(20) }, passingMark: 3m);
        Assert.Equal(3m, r.ObtainedMarks);
        Assert.Equal(5m, r.TotalMarks);
    }

    [Fact]
    public void Unanswered_question_gets_zero()
    {
        var r = GradingCalculator.Calculate(new[] { Q1(null), Q2(null) }, passingMark: 1m);
        Assert.Equal(0m, r.ObtainedMarks);
        Assert.Equal(5m, r.TotalMarks);
        Assert.False(r.IsPassed);
    }

    [Fact]
    public void Score_equal_to_the_passing_mark_passes()
    {
        var r = GradingCalculator.Calculate(new[] { Q1(10), Q2(99) }, passingMark: 2m);
        Assert.Equal(2m, r.ObtainedMarks);
        Assert.True(r.IsPassed);
    }

    [Fact]
    public void Score_below_the_passing_mark_fails()
    {
        var r = GradingCalculator.Calculate(new[] { Q1(10), Q2(99) }, passingMark: 2.5m);
        Assert.False(r.IsPassed);
    }

    [Fact]
    public void Question_without_a_correct_option_never_earns_marks()
    {
        var r = GradingCalculator.Calculate(new[] { new GradedQuestion(4m, null, 7) }, passingMark: 1m);
        Assert.Equal(0m, r.ObtainedMarks);
        Assert.Equal(4m, r.TotalMarks);
    }

    [Fact]
    public void Decimal_marks_add_up_exactly()
    {
        var qs = new[] { new GradedQuestion(0.5m, 1, 1), new GradedQuestion(1.5m, 2, 2), new GradedQuestion(2.25m, 3, 9) };
        var r = GradingCalculator.Calculate(qs, passingMark: 2m);
        Assert.Equal(2.0m, r.ObtainedMarks);
        Assert.Equal(4.25m, r.TotalMarks);
        Assert.True(r.IsPassed);
    }
}
