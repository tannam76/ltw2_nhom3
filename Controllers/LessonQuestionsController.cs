using CourseManagement.Data;
using CourseManagement.DTOs.LessonQuestion;
using CourseManagement.Extensions;
using CourseManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/lesson-questions")]
[Authorize]
public class LessonQuestionsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<LessonQuestionDto>>> GetByLesson(
        [FromQuery] int lessonId,
        [FromQuery] bool showCorrect = false,
        CancellationToken cancellationToken = default)
    {
        if (lessonId <= 0)
            return BadRequest(new { message = "lessonId là bắt buộc." });

        var lesson = await db.Lessons.Include(l => l.Course).AsNoTracking().FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound();

        var userId = User.GetUserId();
        var isOwnerOrAdmin = User.IsAdmin() || lesson.Course.InstructorId == userId;
        var isEnrolled = await db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == lesson.CourseId, cancellationToken);
        if (!isOwnerOrAdmin && !isEnrolled && !lesson.IsFreePreview)
            return Forbid();

        var questions = await db.LessonQuestions
            .AsNoTracking()
            .Include(q => q.Creator)
            .Include(q => q.Options)
            .Where(q => q.LessonId == lessonId)
            .OrderBy(q => q.Order)
            .ToListAsync(cancellationToken);

        return Ok(questions.Select(q => ToDto(q, showCorrect && isOwnerOrAdmin)));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LessonQuestionDto>> GetById(int id, [FromQuery] bool showCorrect = false, CancellationToken cancellationToken = default)
    {
        var question = await db.LessonQuestions
            .AsNoTracking()
            .Include(q => q.Lesson).ThenInclude(l => l.Course)
            .Include(q => q.Creator)
            .Include(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);

        if (question is null) return NotFound();

        var userId = User.GetUserId();
        var isOwnerOrAdmin = User.IsAdmin() || question.Lesson.Course.InstructorId == userId;
        return Ok(ToDto(question, showCorrect && isOwnerOrAdmin));
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPost]
    public async Task<ActionResult<LessonQuestionDto>> Create([FromBody] CreateLessonQuestionDto dto, CancellationToken cancellationToken)
    {
        var lesson = await db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == dto.LessonId, cancellationToken);
        if (lesson is null)
            return BadRequest(new { message = "Bài học không tồn tại." });

        var currentUserId = User.GetUserId();
        if (!User.IsAdmin() && lesson.Course.InstructorId != currentUserId)
            return Forbid();

        if (!Enum.TryParse<QuestionType>(dto.Type, ignoreCase: true, out var type))
            return BadRequest(new { message = "Type phải là 'Essay' hoặc 'MultipleChoice'." });

        if (type == QuestionType.MultipleChoice && dto.Options.Count < 2)
            return BadRequest(new { message = "Câu trắc nghiệm phải có ít nhất 2 lựa chọn." });

        if (type == QuestionType.MultipleChoice && dto.Options.Count(o => o.IsCorrect) != 1)
            return BadRequest(new { message = "Câu trắc nghiệm phải có đúng 1 đáp án đúng." });

        int nextOrder = dto.Order > 0
            ? dto.Order
            : (await db.LessonQuestions.Where(q => q.LessonId == dto.LessonId).MaxAsync(q => (int?)q.Order, cancellationToken) ?? 0) + 1;

        var question = new LessonQuestion
        {
            LessonId = dto.LessonId,
            CreatorId = currentUserId,
            QuestionText = dto.QuestionText.Trim(),
            Type = type,
            Order = nextOrder,
            CreatedAt = DateTime.UtcNow,
            Options = type == QuestionType.MultipleChoice
                ? dto.Options.Select((o, i) => new LessonQuestionOption
                {
                    Text = o.Text.Trim(),
                    IsCorrect = o.IsCorrect,
                    Order = o.Order > 0 ? o.Order : i
                }).ToList()
                : []
        };

        db.LessonQuestions.Add(question);
        await db.SaveChangesAsync(cancellationToken);
        await db.Entry(question).Reference(q => q.Creator).LoadAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = question.Id }, ToDto(question, showCorrect: true));
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<LessonQuestionDto>> Update(int id, [FromBody] UpdateLessonQuestionDto dto, CancellationToken cancellationToken)
    {
        var question = await db.LessonQuestions
            .Include(q => q.Lesson).ThenInclude(l => l.Course)
            .Include(q => q.Creator)
            .Include(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);

        if (question is null) return NotFound();
        if (!User.IsAdmin() && question.Lesson.Course.InstructorId != User.GetUserId())
            return Forbid();

        question.QuestionText = dto.QuestionText.Trim();
        question.Order = dto.Order > 0 ? dto.Order : question.Order;

        if (question.Type == QuestionType.MultipleChoice)
        {
            if (dto.Options.Count < 2)
                return BadRequest(new { message = "Câu trắc nghiệm phải có ít nhất 2 lựa chọn." });
            if (dto.Options.Count(o => o.IsCorrect) != 1)
                return BadRequest(new { message = "Câu trắc nghiệm phải có đúng 1 đáp án đúng." });

            db.LessonQuestionOptions.RemoveRange(question.Options);
            question.Options = dto.Options.Select((o, i) => new LessonQuestionOption
            {
                LessonQuestionId = question.Id,
                Text = o.Text.Trim(),
                IsCorrect = o.IsCorrect,
                Order = o.Order > 0 ? o.Order : i
            }).ToList();
        }

        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToDto(question, showCorrect: true));
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var question = await db.LessonQuestions
            .Include(q => q.Lesson).ThenInclude(l => l.Course)
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);

        if (question is null) return NotFound();
        if (!User.IsAdmin() && question.Lesson.Course.InstructorId != User.GetUserId())
            return Forbid();

        db.LessonQuestions.Remove(question);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/answer")]
    public async Task<ActionResult<LessonQuestionAnswerDto>> SubmitAnswer(int id, [FromBody] SubmitAnswerDto dto, CancellationToken cancellationToken)
    {
        var question = await db.LessonQuestions
            .Include(q => q.Lesson)
            .Include(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (question is null) return NotFound(new { message = "Câu hỏi không tồn tại." });

        var currentUserId = User.GetUserId();
        var isEnrolled = User.IsAdmin() || await db.Enrollments.AnyAsync(
            e => e.UserId == currentUserId && e.CourseId == question.Lesson.CourseId, cancellationToken);
        if (!isEnrolled) return Forbid();

        if (question.Type == QuestionType.Essay)
        {
            if (string.IsNullOrWhiteSpace(dto.EssayText))
                return BadRequest(new { message = "Câu tự luận cần có nội dung trả lời." });
        }
        else
        {
            if (dto.SelectedOptionIndex is null)
                return BadRequest(new { message = "Câu trắc nghiệm cần chọn một đáp án." });
            if (dto.SelectedOptionIndex < 0 || dto.SelectedOptionIndex >= question.Options.Count)
                return BadRequest(new { message = "Chỉ số đáp án không hợp lệ." });
        }

        var existing = await db.LessonQuestionAnswers
            .FirstOrDefaultAsync(a => a.LessonQuestionId == id && a.UserId == currentUserId, cancellationToken);

        bool isNew = existing is null;
        if (existing is not null)
        {
            existing.EssayText = dto.EssayText?.Trim();
            existing.SelectedOptionIndex = dto.SelectedOptionIndex;
            existing.SubmittedAt = DateTime.UtcNow;
            existing.Score = null;
            existing.InstructorFeedback = null;
            existing.GradedAt = null;
        }
        else
        {
            existing = new LessonQuestionAnswer
            {
                LessonQuestionId = id,
                UserId = currentUserId,
                EssayText = dto.EssayText?.Trim(),
                SelectedOptionIndex = dto.SelectedOptionIndex,
                SubmittedAt = DateTime.UtcNow
            };
            db.LessonQuestionAnswers.Add(existing);
        }

        await db.SaveChangesAsync(cancellationToken);

        bool? isCorrect = null;
        if (question.Type == QuestionType.MultipleChoice)
        {
            var ordered = question.Options.OrderBy(o => o.Order).ToList();
            var correctOption = ordered.FirstOrDefault(o => o.IsCorrect);
            int correctIndex = correctOption is null ? -1 : ordered.IndexOf(correctOption);
            isCorrect = existing.SelectedOptionIndex == correctIndex;
        }

        await db.Entry(existing).Reference(a => a.User).LoadAsync(cancellationToken);
        return isNew
            ? CreatedAtAction(nameof(GetAnswers), new { id }, ToAnswerDto(existing, isCorrect))
            : Ok(ToAnswerDto(existing, isCorrect));
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpGet("{id:int}/answers")]
    public async Task<ActionResult<IEnumerable<LessonQuestionAnswerDto>>> GetAnswers(int id, CancellationToken cancellationToken)
    {
        var question = await db.LessonQuestions
            .AsNoTracking()
            .Include(q => q.Lesson).ThenInclude(l => l.Course)
            .Include(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (question is null) return NotFound();

        if (!User.IsAdmin() && question.Lesson.Course.InstructorId != User.GetUserId())
            return Forbid();

        var answers = await db.LessonQuestionAnswers
            .AsNoTracking()
            .Include(a => a.User)
            .Where(a => a.LessonQuestionId == id)
            .OrderByDescending(a => a.SubmittedAt)
            .ToListAsync(cancellationToken);

        int? correctIndex = null;
        if (question.Type == QuestionType.MultipleChoice)
        {
            var ordered = question.Options.OrderBy(o => o.Order).ToList();
            var correct = ordered.FirstOrDefault(o => o.IsCorrect);
            correctIndex = correct is null ? null : ordered.IndexOf(correct);
        }

        return Ok(answers.Select(a =>
        {
            bool? isCorrect = question.Type == QuestionType.MultipleChoice
                ? a.SelectedOptionIndex == correctIndex
                : null;
            return ToAnswerDto(a, isCorrect);
        }));
    }

    [HttpGet("{id:int}/answers/my")]
    public async Task<ActionResult<LessonQuestionAnswerDto>> GetMyAnswer(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var question = await db.LessonQuestions
            .AsNoTracking()
            .Include(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (question is null) return NotFound();

        var answer = await db.LessonQuestionAnswers
            .AsNoTracking()
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.LessonQuestionId == id && a.UserId == userId, cancellationToken);
        if (answer is null) return NotFound(new { message = "Bạn chưa trả lời câu này." });

        bool? isCorrect = null;
        if (question.Type == QuestionType.MultipleChoice)
        {
            var ordered = question.Options.OrderBy(o => o.Order).ToList();
            var correct = ordered.FirstOrDefault(o => o.IsCorrect);
            int cIdx = correct is null ? -1 : ordered.IndexOf(correct);
            isCorrect = answer.SelectedOptionIndex == cIdx;
        }

        return Ok(ToAnswerDto(answer, isCorrect));
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPatch("answers/{answerId:int}/grade")]
    public async Task<ActionResult<LessonQuestionAnswerDto>> GradeAnswer(int answerId, [FromBody] GradeAnswerDto dto, CancellationToken cancellationToken)
    {
        var answer = await db.LessonQuestionAnswers
            .Include(a => a.User)
            .Include(a => a.LessonQuestion).ThenInclude(q => q.Lesson).ThenInclude(l => l.Course)
            .FirstOrDefaultAsync(a => a.Id == answerId, cancellationToken);

        if (answer is null) return NotFound();
        if (!User.IsAdmin() && answer.LessonQuestion.Lesson.Course.InstructorId != User.GetUserId())
            return Forbid();

        if (answer.LessonQuestion.Type != QuestionType.Essay)
            return BadRequest(new { message = "Chỉ chấm điểm thủ công cho câu tự luận." });

        answer.Score = dto.Score;
        answer.InstructorFeedback = dto.Feedback?.Trim();
        answer.GradedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToAnswerDto(answer, isCorrect: null));
    }

    private static LessonQuestionDto ToDto(LessonQuestion q, bool showCorrect)
    {
        var ordered = q.Options.OrderBy(o => o.Order).ToList();
        return new LessonQuestionDto
        {
            Id = q.Id,
            LessonId = q.LessonId,
            CreatorId = q.CreatorId,
            CreatorName = q.Creator?.FullName ?? string.Empty,
            QuestionText = q.QuestionText,
            Type = q.Type.ToString(),
            Order = q.Order,
            CreatedAt = q.CreatedAt,
            Options = ordered.Select(o => new LessonQuestionOptionDto
            {
                Id = o.Id,
                Text = o.Text,
                Order = o.Order,
                IsCorrect = showCorrect ? o.IsCorrect : null
            }).ToList()
        };
    }

    private static LessonQuestionAnswerDto ToAnswerDto(LessonQuestionAnswer a, bool? isCorrect) => new()
    {
        Id = a.Id,
        LessonQuestionId = a.LessonQuestionId,
        UserId = a.UserId,
        UserName = a.User?.FullName ?? string.Empty,
        EssayText = a.EssayText,
        SelectedOptionIndex = a.SelectedOptionIndex,
        IsCorrect = isCorrect,
        Score = a.Score,
        InstructorFeedback = a.InstructorFeedback,
        SubmittedAt = a.SubmittedAt,
        GradedAt = a.GradedAt
    };
}
