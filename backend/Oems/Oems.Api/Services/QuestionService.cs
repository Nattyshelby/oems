using Microsoft.EntityFrameworkCore;
using Oems.Api.Data;
using Oems.Api.Dtos;
using Oems.Api.Middleware;
using Oems.Api.Models;

namespace Oems.Api.Services;

public interface IQuestionService
{
    Task<List<QuestionDto>> ListAsync(int examId, int instructorId);
    Task<QuestionDto> AddAsync(int examId, QuestionRequest request, int instructorId);
    Task<QuestionDto> UpdateAsync(int examId, int questionId, QuestionRequest request, int instructorId);
    Task DeleteAsync(int examId, int questionId, int instructorId);
    Task<List<QuestionDto>> ReorderAsync(int examId, IEnumerable<int> questionIds, int instructorId);
}

/// <summary>Business rules for the questions and answer keys of an exam (US-12).</summary>
public class QuestionService : IQuestionService
{
    private const int MinQuestionsWhenPublished = 5;
    private readonly OemsDbContext _db;

    public QuestionService(OemsDbContext db) => _db = db;

    // ---------------------------------------------------------------- queries

    public async Task<List<QuestionDto>> ListAsync(int examId, int instructorId)
    {
        await FindOwnedExamAsync(examId, instructorId);
        return await LoadAsync(examId);
    }

    // ---------------------------------------------------------------- add

    public async Task<QuestionDto> AddAsync(int examId, QuestionRequest r, int instructorId)
    {
        await FindEditableExamAsync(examId, instructorId);
        Validate(r);

        var nextOrder = (await _db.Questions.Where(q => q.ExamId == examId).MaxAsync(q => (int?)q.DisplayOrder) ?? 0) + 1;
        var question = new Question
        {
            ExamId = examId,
            QuestionText = r.QuestionText.Trim(),
            QuestionType = r.QuestionType,
            Marks = r.Marks,
            DisplayOrder = nextOrder,
            Options = BuildOptions(r)
        };
        _db.Questions.Add(question);
        await _db.SaveChangesAsync();
        return await LoadOneAsync(question.QuestionId);
    }

    // ---------------------------------------------------------------- edit

    public async Task<QuestionDto> UpdateAsync(int examId, int questionId, QuestionRequest r, int instructorId)
    {
        var exam = await FindEditableExamAsync(examId, instructorId);
        var question = await FindQuestionAsync(examId, questionId);
        Validate(r);

        // A published exam must keep a reachable passing mark after the change.
        if (exam.Status == "Published")
        {
            var othersTotal = await _db.Questions.Where(q => q.ExamId == examId && q.QuestionId != questionId).SumAsync(q => (decimal?)q.Marks) ?? 0m;
            if (othersTotal + r.Marks < exam.PassingMark)
                throw new ApiException(StatusCodes.Status409Conflict,
                    $"This change would make the total marks lower than the passing mark ({exam.PassingMark}). Lower the passing mark first.");
        }

        // Replace the options in two steps (inside one transaction) so the database's
        // "one correct option" and "unique order" rules never see old and new rows together.
        await using var tx = await _db.Database.BeginTransactionAsync();
        var oldOptions = await _db.QuestionOptions.Where(o => o.QuestionId == questionId).ToListAsync();
        _db.QuestionOptions.RemoveRange(oldOptions);
        await _db.SaveChangesAsync();

        question.QuestionText = r.QuestionText.Trim();
        question.QuestionType = r.QuestionType;
        question.Marks = r.Marks;
        var options = BuildOptions(r);
        foreach (var o in options) o.QuestionId = questionId;
        _db.QuestionOptions.AddRange(options);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return await LoadOneAsync(questionId);
    }

    // ---------------------------------------------------------------- delete

    public async Task DeleteAsync(int examId, int questionId, int instructorId)
    {
        var exam = await FindEditableExamAsync(examId, instructorId);
        var question = await FindQuestionAsync(examId, questionId);

        if (exam.Status == "Published")
        {
            var remaining = await _db.Questions.Where(q => q.ExamId == examId && q.QuestionId != questionId).ToListAsync();
            if (remaining.Count < MinQuestionsWhenPublished)
                throw new ApiException(StatusCodes.Status409Conflict,
                    $"A published exam needs at least {MinQuestionsWhenPublished} questions, so this one cannot be deleted.");
            if (remaining.Sum(q => q.Marks) < exam.PassingMark)
                throw new ApiException(StatusCodes.Status409Conflict,
                    $"Deleting this question would make the total marks lower than the passing mark ({exam.PassingMark}).");
        }

        // The question's options go with it (ON DELETE CASCADE).
        _db.Questions.Remove(question);
        await _db.SaveChangesAsync();
    }

    // ---------------------------------------------------------------- reorder

    public async Task<List<QuestionDto>> ReorderAsync(int examId, IEnumerable<int> questionIds, int instructorId)
    {
        await FindEditableExamAsync(examId, instructorId);
        var wanted = questionIds.ToList();
        var questions = await _db.Questions.Where(q => q.ExamId == examId).ToListAsync();

        if (wanted.Count != wanted.Distinct().Count() || wanted.Count != questions.Count
            || !questions.Select(q => q.QuestionId).OrderBy(x => x).SequenceEqual(wanted.OrderBy(x => x)))
            throw new ApiException(StatusCodes.Status400BadRequest, "Validation failed.",
                new List<string> { "The list must contain every question of this exam exactly once." });

        // Two steps because (ExamId, DisplayOrder) is unique: park the rows on negative numbers first.
        await using var tx = await _db.Database.BeginTransactionAsync();
        for (var i = 0; i < questions.Count; i++) questions[i].DisplayOrder = -(i + 1);
        await _db.SaveChangesAsync();
        foreach (var q in questions) q.DisplayOrder = wanted.IndexOf(q.QuestionId) + 1;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return await LoadAsync(examId);
    }

    // ---------------------------------------------------------------- helpers

    private static ApiException ExamNotFound() => new(StatusCodes.Status404NotFound, "Exam not found.");

    // Another instructor's exam is reported as "not found", so its existence is not revealed.
    private async Task<Exam> FindOwnedExamAsync(int examId, int instructorId) =>
        await _db.Exams.AsNoTracking().FirstOrDefaultAsync(e => e.ExamId == examId && e.InstructorId == instructorId)
        ?? throw ExamNotFound();

    /// <summary>The exam, if its questions may be changed: not open, not closed and without attempts.</summary>
    private async Task<Exam> FindEditableExamAsync(int examId, int instructorId)
    {
        var exam = await FindOwnedExamAsync(examId, instructorId);
        var phase = ExamRules.GetPhase(exam, DateTime.UtcNow);
        var hasAttempts = await _db.Attempts.AnyAsync(a => a.ExamId == examId);
        if (hasAttempts || phase == ExamRules.Open || phase == ExamRules.Closed)
            throw new ApiException(StatusCodes.Status409Conflict,
                "This exam is already open or has been taken, so its questions and answer keys can no longer be changed.");
        return exam;
    }

    private async Task<Question> FindQuestionAsync(int examId, int questionId) =>
        await _db.Questions.FirstOrDefaultAsync(q => q.QuestionId == questionId && q.ExamId == examId)
        ?? throw new ApiException(StatusCodes.Status404NotFound, "Question not found.");

    /// <summary>Rules that depend on more than one field. Throws 400 with a message per problem.</summary>
    private static void Validate(QuestionRequest r)
    {
        var details = new List<string>();
        if (string.IsNullOrWhiteSpace(r.QuestionText)) details.Add("Question text is required.");

        var options = r.Options ?? new List<OptionRequest>();
        if (r.QuestionType == "TrueFalse")
        {
            if (options.Count != 2) details.Add("A true/false question needs exactly two options.");
        }
        else
        {
            if (options.Count < 2) details.Add("A multiple-choice question needs at least two options.");
            if (options.Count > 6) details.Add("A multiple-choice question can have at most six options.");
        }

        if (options.Any(o => string.IsNullOrWhiteSpace(o.OptionText))) details.Add("Option text is required.");
        var texts = options.Select(o => o.OptionText.Trim().ToLowerInvariant()).ToList();
        if (texts.Count != texts.Distinct().Count()) details.Add("Options must be different from each other.");
        if (options.Count(o => o.IsCorrect) != 1) details.Add("Mark exactly one option as the correct answer.");

        if (details.Count > 0)
            throw new ApiException(StatusCodes.Status400BadRequest, "Validation failed.", details);
    }

    private static List<QuestionOption> BuildOptions(QuestionRequest r) =>
        r.Options.Select((o, i) => new QuestionOption
        {
            OptionText = o.OptionText.Trim(),
            IsCorrect = o.IsCorrect,
            DisplayOrder = i + 1
        }).ToList();

    private async Task<List<QuestionDto>> LoadAsync(int examId) =>
        (await _db.Questions.AsNoTracking().Include(q => q.Options)
            .Where(q => q.ExamId == examId).OrderBy(q => q.DisplayOrder).ToListAsync())
        .Select(ToDto).ToList();

    private async Task<QuestionDto> LoadOneAsync(int questionId) =>
        ToDto(await _db.Questions.AsNoTracking().Include(q => q.Options).FirstAsync(q => q.QuestionId == questionId));

    private static QuestionDto ToDto(Question q) => new()
    {
        QuestionId = q.QuestionId,
        ExamId = q.ExamId,
        QuestionText = q.QuestionText,
        QuestionType = q.QuestionType,
        Marks = q.Marks,
        DisplayOrder = q.DisplayOrder,
        Options = q.Options.OrderBy(o => o.DisplayOrder)
            .Select(o => new OptionDto { OptionId = o.OptionId, OptionText = o.OptionText, IsCorrect = o.IsCorrect, DisplayOrder = o.DisplayOrder })
            .ToList()
    };
}
