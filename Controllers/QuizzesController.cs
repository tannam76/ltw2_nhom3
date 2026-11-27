using CourseManagement.Data;
using CourseManagement.DTOs.Quiz;
using CourseManagement.Extensions;
using CourseManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class QuizzesController(AppDbContext db) : ControllerBase
{
    [Authorize]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<QuizDto>>> GetQuizzes(
        [FromQuery] int? lessonId,
        [FromQuery] int? courseId,
        CancellationToken cancellationToken)
    {
        if (lessonId is null && courseId is null)
            return BadRequest(new { message = "Vui lòng cung cấp lessonId hoặc courseId." });

        var userId = User.GetUserId();
        var isAdmin = User.IsAdmin();

        var query = db.Quizzes
            .AsNoTracking()
            .Include(q => q.Course)
            .Include(q => q.Questions.OrderBy(qq => qq.Order))
                .ThenInclude(qq => qq.Options.OrderBy(o => o.Order))
            .AsQueryable();

        if (lessonId.HasValue)
            query = query.Where(q => q.LessonId == lessonId.Value);
        if (courseId.HasValue)
            query = query.Where(q => q.CourseId == courseId.Value);

        var quizzes = await query.OrderBy(q => q.Id).ToListAsync(cancellationToken);
        if (quizzes.Count == 0)
            return Ok(Array.Empty<QuizDto>());

        var targetCourseId = quizzes[0].CourseId;
        var isOwner = quizzes[0].Course.InstructorId == userId;
        var isEnrolled = await db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == targetCourseId, cancellationToken);

        if (!isAdmin && !isOwner && !isEnrolled)
            return Forbid();

        var showCorrect = isAdmin || isOwner;
        return Ok(quizzes.Select(q => ToDto(q, showCorrect)));
    }

    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<QuizDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var quiz = await db.Quizzes
            .AsNoTracking()
            .Include(q => q.Course)
            .Include(q => q.Questions.OrderBy(qq => qq.Order))
                .ThenInclude(qq => qq.Options.OrderBy(o => o.Order))
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);

        if (quiz is null) return NotFound(new { message = "Không tìm thấy bài kiểm tra." });

        var userId = User.GetUserId();
        var isOwnerOrAdmin = User.IsAdmin() || quiz.Course.InstructorId == userId;
        if (!isOwnerOrAdmin)
        {
            var isEnrolled = await db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == quiz.CourseId, cancellationToken);
            if (!isEnrolled || !quiz.IsPublished) return Forbid();
        }

        return Ok(ToDto(quiz, isOwnerOrAdmin));
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPost]
    public async Task<ActionResult<QuizDto>> Create([FromBody] CreateQuizDto dto, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([dto.CourseId], cancellationToken);
        if (course is null)
            return BadRequest(new { message = "Khóa học không tồn tại." });

        var userId = User.GetUserId();
        if (!User.IsAdmin() && course.InstructorId != userId)
            return Forbid();

        if (dto.LessonId.HasValue)
        {
            var lesson = await db.Lessons.FirstOrDefaultAsync(l => l.Id == dto.LessonId.Value && l.CourseId == dto.CourseId, cancellationToken);
            if (lesson is null)
                return BadRequest(new { message = "Bài học không thuộc khóa học này." });
        }

        var quiz = new Quiz
        {
            CourseId = dto.CourseId,
            LessonId = dto.LessonId,
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim(),
            PassingScore = dto.PassingScore,
            TimeLimitMinutes = dto.TimeLimitMinutes,
            MaxAttempts = dto.MaxAttempts,
            IsPublished = dto.IsPublished,
            CreatedAt = DateTime.UtcNow,
            Questions = dto.Questions.Select((q, qi) => BuildQuestion(q, qi + 1, dto.CourseId, dto.LessonId, course.InstructorId)).ToList()
        };

        db.Quizzes.Add(quiz);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = quiz.Id }, ToDto(quiz, showCorrect: true));
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<QuizDto>> Update(int id, [FromBody] UpdateQuizDto dto, CancellationToken cancellationToken)
    {
        var quiz = await db.Quizzes
            .Include(q => q.Course)
            .Include(q => q.Questions).ThenInclude(qq => qq.Options)
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);

        if (quiz is null) return NotFound();

        var userId = User.GetUserId();
        if (!User.IsAdmin() && quiz.Course.InstructorId != userId)
            return Forbid();

        quiz.Title = dto.Title.Trim();
        quiz.Description = dto.Description?.Trim();
        quiz.PassingScore = dto.PassingScore;
        quiz.TimeLimitMinutes = dto.TimeLimitMinutes;
        quiz.MaxAttempts = dto.MaxAttempts;
        quiz.IsPublished = dto.IsPublished;

        db.QuestionOptions.RemoveRange(quiz.Questions.SelectMany(q => q.Options));
        db.Questions.RemoveRange(quiz.Questions);

        quiz.Questions = dto.Questions.Select((q, qi) =>
        {
            var built = BuildQuestion(q, qi + 1, quiz.CourseId, quiz.LessonId, quiz.Course.InstructorId);
            built.QuizId = quiz.Id;
            return built;
        }).ToList();

        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToDto(quiz, showCorrect: true));
    }

    [Authorize]
    [HttpPost("{id:int}/start")]
    public async Task<ActionResult<QuizAttemptDto>> StartAttempt(int id, CancellationToken cancellationToken)
    {
        var quiz = await db.Quizzes
            .Include(q => q.Questions)
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);

        if (quiz is null || !quiz.IsPublished)
            return NotFound(new { message = "Bài kiểm tra không tồn tại hoặc chưa mở." });

        var userId = User.GetUserId();
        var isEnrolled = User.IsAdmin() || await db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == quiz.CourseId, cancellationToken);
        if (!isEnrolled)
            return Forbid();

        var activeAttempt = await db.QuizAttempts
            .FirstOrDefaultAsync(a => a.QuizId == id && a.UserId == userId && !a.IsCompleted, cancellationToken);

        if (activeAttempt is not null)
        {
            if (activeAttempt.ExpiresAt is null || activeAttempt.ExpiresAt > DateTime.UtcNow)
            {
                return Ok(new QuizAttemptDto
                {
                    Id = activeAttempt.Id,
                    QuizId = quiz.Id,
                    QuizTitle = quiz.Title,
                    StartedAt = activeAttempt.StartedAt,
                    ExpiresAt = activeAttempt.ExpiresAt,
                    TotalQuestions = quiz.Questions.Count,
                    PassingScore = quiz.PassingScore,
                    IsCompleted = false
                });
            }

            // Expire overdue attempt cleanly
            activeAttempt.IsCompleted = true;
            activeAttempt.SubmittedAt = activeAttempt.ExpiresAt;
            activeAttempt.TimeSpentSeconds = (int)(activeAttempt.ExpiresAt.Value - activeAttempt.StartedAt).TotalSeconds;
            await db.SaveChangesAsync(cancellationToken);
        }

        if (quiz.MaxAttempts.HasValue)
        {
            var attemptCount = await db.QuizAttempts.CountAsync(a => a.QuizId == id && a.UserId == userId && a.IsCompleted, cancellationToken);
            if (attemptCount >= quiz.MaxAttempts.Value)
                return BadRequest(new { message = $"Bạn đã đạt giới hạn tối đa {quiz.MaxAttempts.Value} lần làm bài." });
        }

        var now = DateTime.UtcNow;
        var attempt = new QuizAttempt
        {
            QuizId = quiz.Id,
            UserId = userId,
            StartedAt = now,
            ExpiresAt = quiz.TimeLimitMinutes.HasValue ? now.AddMinutes(quiz.TimeLimitMinutes.Value) : null,
            TotalQuestions = quiz.Questions.Count,
            IsCompleted = false
        };

        db.QuizAttempts.Add(attempt);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new QuizAttemptDto
        {
            Id = attempt.Id,
            QuizId = quiz.Id,
            QuizTitle = quiz.Title,
            StartedAt = attempt.StartedAt,
            ExpiresAt = attempt.ExpiresAt,
            TotalQuestions = quiz.Questions.Count,
            PassingScore = quiz.PassingScore,
            IsCompleted = false
        });
    }

    [Authorize]
    [HttpPost("{id:int}/submit")]
    public async Task<ActionResult<QuizAttemptDto>> Submit(int id, [FromBody] SubmitQuizAttemptDto dto, CancellationToken cancellationToken)
    {
        var quiz = await db.Quizzes
            .Include(q => q.Questions.OrderBy(qq => qq.Order))
                .ThenInclude(qq => qq.Options.OrderBy(o => o.Order))
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);

        if (quiz is null) return NotFound(new { message = "Không tìm thấy bài kiểm tra." });

        var userId = User.GetUserId();
        var isEnrolled = User.IsAdmin() || await db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == quiz.CourseId, cancellationToken);
        if (!isEnrolled)
            return Forbid();

        QuizAttempt? attempt = null;
        if (dto.AttemptId.HasValue)
        {
            attempt = await db.QuizAttempts.FirstOrDefaultAsync(
                a => a.Id == dto.AttemptId.Value && a.QuizId == id && a.UserId == userId,
                cancellationToken);
            if (attempt is null)
                return NotFound(new { message = "Không tìm thấy lượt làm bài." });
            if (attempt.IsCompleted)
                return Conflict(new { message = "Lượt làm bài này đã được nộp trước đó." });
        }

        var now = DateTime.UtcNow;
        if (attempt is null)
        {
            attempt = new QuizAttempt
            {
                QuizId = quiz.Id,
                UserId = userId,
                StartedAt = now,
                TotalQuestions = quiz.Questions.Count
            };
            db.QuizAttempts.Add(attempt);
        }

        var isOverdue = attempt.ExpiresAt.HasValue && now > attempt.ExpiresAt.Value.AddSeconds(15);

        int totalPoints = 0;
        decimal earnedPoints = 0;
        int correctCount = 0;
        var results = new List<QuizQuestionResultDto>();
        var quizAnswers = new List<QuizAnswer>();

        foreach (var q in quiz.Questions)
        {
            var orderedOptions = q.Options.OrderBy(o => o.Order).ToList();
            var correctOptionIds = orderedOptions.Where(o => o.IsCorrect).Select(o => o.Id).OrderBy(x => x).ToList();

            List<int> selectedIds = [];
            if (dto.SelectedOptions is not null && dto.SelectedOptions.TryGetValue(q.Id, out var idsFromClient))
            {
                selectedIds = idsFromClient.Where(oid => orderedOptions.Any(o => o.Id == oid)).Distinct().OrderBy(x => x).ToList();
            }
            else if (dto.Answers is not null && dto.Answers.TryGetValue(q.Id, out var optionIndex)
                && optionIndex >= 0 && optionIndex < orderedOptions.Count)
            {
                selectedIds = [orderedOptions[optionIndex].Id];
            }

            bool isCorrect = !isOverdue && correctOptionIds.Count > 0 && selectedIds.SequenceEqual(correctOptionIds);
            int qPoints = Math.Max(1, q.Points);
            totalPoints += qPoints;
            if (isCorrect)
            {
                correctCount++;
                earnedPoints += qPoints;
            }

            quizAnswers.Add(new QuizAnswer
            {
                QuestionId = q.Id,
                SelectedOptionId = selectedIds.Count == 1 ? selectedIds[0] : null,
                SelectedOptionIds = string.Join(",", selectedIds),
                IsCorrect = isCorrect,
                PointsEarned = isCorrect ? qPoints : 0
            });

            results.Add(new QuizQuestionResultDto
            {
                QuestionId = q.Id,
                IsCorrect = isCorrect,
                SelectedOptionIds = selectedIds,
                CorrectOptionIds = correctOptionIds,
                Explanation = q.Explanation
            });
        }

        decimal score = totalPoints == 0 ? 0 : Math.Round(earnedPoints / totalPoints * 100m, 2);
        bool passed = !isOverdue && score >= quiz.PassingScore;

        attempt.SubmittedAt = now;
        attempt.IsCompleted = true;
        attempt.CorrectCount = correctCount;
        attempt.TotalQuestions = quiz.Questions.Count;
        attempt.Score = score;
        attempt.Passed = passed;
        attempt.TimeSpentSeconds = Math.Max(1, (int)(now - attempt.StartedAt).TotalSeconds);
        attempt.Answers = quizAnswers;

        await db.SaveChangesAsync(cancellationToken);

        return Ok(new QuizAttemptDto
        {
            Id = attempt.Id,
            QuizId = quiz.Id,
            QuizTitle = quiz.Title,
            StartedAt = attempt.StartedAt,
            SubmittedAt = attempt.SubmittedAt,
            ExpiresAt = attempt.ExpiresAt,
            Score = attempt.Score,
            CorrectCount = attempt.CorrectCount,
            TotalQuestions = attempt.TotalQuestions,
            Passed = attempt.Passed,
            PassingScore = quiz.PassingScore,
            TimeSpentSeconds = attempt.TimeSpentSeconds,
            IsCompleted = true,
            Results = results
        });
    }

    [Authorize]
    [HttpGet("{id:int}/attempts")]
    public async Task<ActionResult<IEnumerable<QuizAttemptDto>>> GetMyAttempts(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var attempts = await db.QuizAttempts
            .AsNoTracking()
            .Include(a => a.Quiz)
            .Where(a => a.QuizId == id && a.UserId == userId && a.IsCompleted)
            .OrderByDescending(a => a.SubmittedAt)
            .Select(a => new QuizAttemptDto
            {
                Id = a.Id,
                QuizId = a.QuizId,
                QuizTitle = a.Quiz.Title,
                StartedAt = a.StartedAt,
                SubmittedAt = a.SubmittedAt,
                ExpiresAt = a.ExpiresAt,
                Score = a.Score,
                CorrectCount = a.CorrectCount,
                TotalQuestions = a.TotalQuestions,
                Passed = a.Passed,
                PassingScore = a.Quiz.PassingScore,
                TimeSpentSeconds = a.TimeSpentSeconds,
                IsCompleted = a.IsCompleted
            })
            .ToListAsync(cancellationToken);

        return Ok(attempts);
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var quiz = await db.Quizzes.Include(q => q.Course).FirstOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (quiz is null) return NotFound();

        if (!User.IsAdmin() && quiz.Course.InstructorId != User.GetUserId())
            return Forbid();

        db.Quizzes.Remove(quiz);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static Question BuildQuestion(CreateQuizQuestionDto q, int order, int courseId, int? lessonId, int instructorId)
    {
        var hasExplicitCorrect = q.Options.Any(o => o.IsCorrect);
        return new Question
        {
            CourseId = courseId,
            LessonId = lessonId,
            InstructorId = instructorId,
            Text = q.Question.Trim(),
            Explanation = q.Explanation?.Trim(),
            Points = Math.Max(1, q.Points),
            AllowMultiple = q.AllowMultiple,
            Order = order,
            CreatedAt = DateTime.UtcNow,
            Options = q.Options.Select((o, oi) => new QuestionOption
            {
                Text = o.Text.Trim(),
                IsCorrect = hasExplicitCorrect ? o.IsCorrect : oi == q.CorrectOptionIndex,
                Order = oi
            }).ToList()
        };
    }

    private static QuizDto ToDto(Quiz q, bool showCorrect) => new()
    {
        Id = q.Id,
        CourseId = q.CourseId,
        LessonId = q.LessonId,
        Title = q.Title,
        Description = q.Description,
        PassingScore = q.PassingScore,
        TimeLimitMinutes = q.TimeLimitMinutes,
        MaxAttempts = q.MaxAttempts,
        IsPublished = q.IsPublished,
        QuestionCount = q.Questions.Count,
        Questions = q.Questions.OrderBy(qq => qq.Order).Select(qq => new QuizQuestionDto
        {
            Id = qq.Id,
            Question = qq.Text,
            Explanation = showCorrect ? qq.Explanation : null,
            Points = qq.Points,
            AllowMultiple = qq.AllowMultiple,
            Order = qq.Order,
            Options = qq.Options.OrderBy(o => o.Order).Select(o => new QuizOptionDto
            {
                Id = o.Id,
                Text = o.Text,
                Order = o.Order,
                IsCorrect = showCorrect ? o.IsCorrect : null
            }).ToList()
        }).ToList()
    };
}
