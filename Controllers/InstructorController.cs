using System.ComponentModel.DataAnnotations;
using CourseManagement.Data;
using CourseManagement.Extensions;
using CourseManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Instructor,Admin")]
public class InstructorController(AppDbContext db) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var instructorId = User.GetUserId();
        var isAdmin = User.IsAdmin();

        var myCourses = await db.Courses
            .AsNoTracking()
            .Include(c => c.Category)
            .Include(c => c.Lessons)
            .Where(c => isAdmin || c.InstructorId == instructorId)
            .ToListAsync(cancellationToken);

        var courseIds = myCourses.Select(c => c.Id).ToList();

        var paidItems = await db.OrderItems
            .AsNoTracking()
            .Include(oi => oi.Order)
            .Where(oi => courseIds.Contains(oi.CourseId) && oi.Order.Status == OrderStatus.Paid)
            .ToListAsync(cancellationToken);

        var totalRevenue = paidItems.Sum(i => i.FinalPrice);
        var totalStudents = await db.Enrollments
            .AsNoTracking()
            .Where(e => courseIds.Contains(e.CourseId))
            .Select(e => e.UserId)
            .Distinct()
            .CountAsync(cancellationToken);

        var totalEnrollments = myCourses.Sum(c => c.EnrollmentCount);
        var ratedCourses = myCourses.Where(c => c.ReviewCount > 0).ToList();
        var avgRating = ratedCourses.Count > 0 ? Math.Round(ratedCourses.Average(c => c.AverageRating), 2) : 0m;

        var sixMonthsAgo = DateTime.UtcNow.AddMonths(-5);
        var monthStart = new DateTime(sixMonthsAgo.Year, sixMonthsAgo.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var revenueChart = Enumerable.Range(0, 6).Select(offset =>
        {
            var m = monthStart.AddMonths(offset);
            var mNext = m.AddMonths(1);
            var rev = paidItems
                .Where(i => (i.Order.PaidAt ?? i.Order.CreatedAt) >= m && (i.Order.PaidAt ?? i.Order.CreatedAt) < mNext)
                .Sum(i => i.FinalPrice);
            var ordersCount = paidItems
                .Where(i => (i.Order.PaidAt ?? i.Order.CreatedAt) >= m && (i.Order.PaidAt ?? i.Order.CreatedAt) < mNext)
                .Count();

            return new
            {
                month = $"{m.Month:D2}/{m.Year}",
                revenue = rev,
                enrollments = ordersCount
            };
        }).ToList();

        var topCourses = myCourses
            .OrderByDescending(c => c.EnrollmentCount)
            .Take(5)
            .Select(c => new
            {
                c.Id,
                c.Title,
                c.Status,
                c.EnrollmentCount,
                c.AverageRating,
                c.ReviewCount,
                Revenue = paidItems.Where(i => i.CourseId == c.Id).Sum(i => i.FinalPrice)
            })
            .ToList();

        var recentReviews = await db.Reviews
            .AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.Course)
            .Where(r => courseIds.Contains(r.CourseId) && r.IsVisible)
            .OrderByDescending(r => r.CreatedAt)
            .Take(5)
            .Select(r => new
            {
                r.Id,
                StudentName = r.User.FullName,
                CourseTitle = r.Course.Title,
                r.Rating,
                r.Comment,
                r.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            totalCourses = myCourses.Count,
            publishedCourses = myCourses.Count(c => c.Status == CourseStatus.Published),
            pendingCourses = myCourses.Count(c => c.Status == CourseStatus.PendingReview),
            draftCourses = myCourses.Count(c => c.Status == CourseStatus.Draft),
            totalStudents,
            totalEnrollments,
            totalRevenue,
            averageRating = avgRating,
            revenueChart,
            topCourses,
            recentReviews
        });
    }

    [HttpGet("courses")]
    public async Task<IActionResult> GetMyCourses([FromQuery] string? status = null, CancellationToken cancellationToken = default)
    {
        var instructorId = User.GetUserId();
        var query = db.Courses
            .AsNoTracking()
            .Include(c => c.Instructor)
            .Include(c => c.Category)
            .Include(c => c.Lessons)
            .Where(c => User.IsAdmin() || c.InstructorId == instructorId);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<CourseStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(c => c.Status == parsedStatus);
        }

        var courses = await query
            .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt)
            .Select(c => CoursesController.ToDto(c))
            .ToListAsync(cancellationToken);

        return Ok(courses);
    }

    [HttpGet("students")]
    public async Task<IActionResult> GetMyStudents([FromQuery] int? courseId = null, CancellationToken cancellationToken = default)
    {
        var instructorId = User.GetUserId();
        var query = db.Enrollments
            .AsNoTracking()
            .Include(e => e.User)
            .Include(e => e.Course)
            .Where(e => User.IsAdmin() || e.Course.InstructorId == instructorId);

        if (courseId.HasValue)
            query = query.Where(e => e.CourseId == courseId.Value);

        var list = await query
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new
            {
                e.Id,
                e.UserId,
                StudentName = e.User.FullName,
                StudentEmail = e.User.Email,
                StudentAvatar = e.User.AvatarUrl,
                e.CourseId,
                CourseTitle = e.Course.Title,
                e.ProgressPercent,
                e.EnrolledAt,
                e.CompletedAt,
                e.LastAccessedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("reviews")]
    public async Task<IActionResult> GetMyReviews(CancellationToken cancellationToken)
    {
        var instructorId = User.GetUserId();
        var reviews = await db.Reviews
            .AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.Course)
            .Where(r => (User.IsAdmin() || r.Course.InstructorId == instructorId) && r.IsVisible)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.Id,
                r.CourseId,
                CourseTitle = r.Course.Title,
                StudentName = r.User.FullName,
                StudentAvatar = r.User.AvatarUrl,
                r.Rating,
                r.Comment,
                r.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(reviews);
    }

    [HttpGet("question-bank")]
    public async Task<IActionResult> GetQuestionBank([FromQuery] int? courseId = null, CancellationToken cancellationToken = default)
    {
        var instructorId = User.GetUserId();
        var query = db.Questions
            .AsNoTracking()
            .Include(q => q.Options.OrderBy(o => o.Order))
            .Include(q => q.Course)
            .Where(q => User.IsAdmin() || q.InstructorId == instructorId);

        if (courseId.HasValue)
            query = query.Where(q => q.CourseId == courseId.Value);

        var items = await query
            .OrderByDescending(q => q.CreatedAt)
            .Select(q => new
            {
                q.Id,
                q.CourseId,
                CourseTitle = q.Course != null ? q.Course.Title : null,
                q.QuizId,
                q.LessonId,
                q.Text,
                q.Explanation,
                q.Points,
                q.AllowMultiple,
                q.CreatedAt,
                Options = q.Options.OrderBy(o => o.Order).Select(o => new
                {
                    o.Id,
                    o.Text,
                    o.IsCorrect,
                    o.Order
                })
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpPost("question-bank")]
    public async Task<IActionResult> CreateBankQuestion([FromBody] BankQuestionRequest dto, CancellationToken cancellationToken)
    {
        var instructorId = User.GetUserId();
        if (dto.CourseId.HasValue)
        {
            var course = await db.Courses.FindAsync([dto.CourseId.Value], cancellationToken);
            if (course is null) return BadRequest(new { message = "Khóa học không tồn tại." });
            if (!User.IsAdmin() && course.InstructorId != instructorId) return Forbid();
        }

        if (dto.Options.Count < 2 || !dto.Options.Any(o => o.IsCorrect))
            return BadRequest(new { message = "Câu hỏi cần ít nhất 2 lựa chọn và tối thiểu 1 đáp án đúng." });

        var question = new Question
        {
            CourseId = dto.CourseId,
            QuizId = dto.QuizId,
            InstructorId = instructorId,
            Text = dto.Text.Trim(),
            Explanation = dto.Explanation?.Trim(),
            Points = Math.Max(1, dto.Points),
            AllowMultiple = dto.AllowMultiple,
            Order = dto.Order,
            CreatedAt = DateTime.UtcNow,
            Options = dto.Options.Select((o, idx) => new QuestionOption
            {
                Text = o.Text.Trim(),
                IsCorrect = o.IsCorrect,
                Order = idx
            }).ToList()
        };

        db.Questions.Add(question);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new { question.Id, question.Text, question.CourseId, question.QuizId });
    }

    [HttpDelete("question-bank/{id:int}")]
    public async Task<IActionResult> DeleteBankQuestion(int id, CancellationToken cancellationToken)
    {
        var question = await db.Questions.FindAsync([id], cancellationToken);
        if (question is null) return NotFound();

        if (!User.IsAdmin() && question.InstructorId != User.GetUserId())
            return Forbid();

        db.Questions.Remove(question);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public class BankQuestionRequest
{
    public int? CourseId { get; set; }
    public int? QuizId { get; set; }
    [Required, StringLength(2000)]
    public string Text { get; set; } = string.Empty;
    [StringLength(2000)]
    public string? Explanation { get; set; }
    public int Points { get; set; } = 1;
    public bool AllowMultiple { get; set; }
    public int Order { get; set; }
    public List<BankOptionRequest> Options { get; set; } = [];
}

public class BankOptionRequest
{
    [Required, StringLength(500)]
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}
