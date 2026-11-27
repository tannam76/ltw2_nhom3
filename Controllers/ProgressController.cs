using CourseManagement.Data;
using CourseManagement.Extensions;
using CourseManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProgressController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetProgress([FromQuery] int courseId, CancellationToken cancellationToken)
    {
        if (courseId <= 0)
            return BadRequest(new { message = "courseId là bắt buộc." });

        var userId = User.GetUserId();
        var course = await db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();

        var isOwnerOrAdmin = User.IsAdmin() || course.InstructorId == userId;
        var enrollment = await db.Enrollments.AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId, cancellationToken);

        if (!isOwnerOrAdmin && enrollment is null)
            return Forbid();

        var lessons = await db.Lessons
            .AsNoTracking()
            .Where(l => l.CourseId == courseId && l.IsPublished)
            .OrderBy(l => l.Order)
            .ToListAsync(cancellationToken);

        var lessonIds = lessons.Select(l => l.Id).ToList();
        var progressMap = await db.LessonProgresses
            .AsNoTracking()
            .Where(lp => lp.UserId == userId && lessonIds.Contains(lp.LessonId))
            .ToDictionaryAsync(lp => lp.LessonId, lp => lp, cancellationToken);

        int total = lessons.Count;
        int completed = progressMap.Values.Count(p => p.IsCompleted);
        int percent = total == 0 ? 0 : (int)Math.Round((double)completed / total * 100);
        int totalWatchedSeconds = progressMap.Values.Sum(p => p.WatchedSeconds);

        var details = lessons.Select(l =>
        {
            progressMap.TryGetValue(l.Id, out var p);
            return new
            {
                l.Id,
                l.Title,
                l.Order,
                l.DurationSeconds,
                IsCompleted = p?.IsCompleted ?? false,
                LastPositionSeconds = p?.LastPositionSeconds ?? 0,
                WatchedSeconds = p?.WatchedSeconds ?? 0,
                UpdatedAt = p?.UpdatedAt
            };
        }).ToList();

        return Ok(new
        {
            userId,
            courseId,
            total,
            completed,
            percent,
            totalWatchedSeconds,
            lastAccessedLessonId = enrollment?.LastAccessedLessonId,
            lessons = details
        });
    }

    [HttpPost("complete")]
    public async Task<IActionResult> MarkComplete([FromBody] ProgressUpdateRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var lesson = await db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == request.LessonId, cancellationToken);
        if (lesson is null) return NotFound(new { message = "Bài học không tồn tại." });

        var enrollment = await db.Enrollments.FirstOrDefaultAsync(
            e => e.UserId == userId && e.CourseId == lesson.CourseId, cancellationToken);
        if (enrollment is null && !User.IsAdmin() && lesson.Course.InstructorId != userId)
            return Forbid();

        var now = DateTime.UtcNow;
        var existing = await db.LessonProgresses
            .FirstOrDefaultAsync(lp => lp.UserId == userId && lp.LessonId == request.LessonId, cancellationToken);

        if (existing is not null)
        {
            existing.IsCompleted = true;
            existing.CompletedAt ??= now;
            if (request.LastPositionSeconds.HasValue)
                existing.LastPositionSeconds = Math.Max(0, request.LastPositionSeconds.Value);
            if (request.WatchedSeconds.HasValue)
                existing.WatchedSeconds = Math.Max(existing.WatchedSeconds, request.WatchedSeconds.Value);
            existing.UpdatedAt = now;
        }
        else
        {
            db.LessonProgresses.Add(new LessonProgress
            {
                UserId = userId,
                LessonId = request.LessonId,
                IsCompleted = true,
                LastPositionSeconds = Math.Max(0, request.LastPositionSeconds ?? 0),
                WatchedSeconds = Math.Max(0, request.WatchedSeconds ?? lesson.DurationSeconds),
                CompletedAt = now,
                UpdatedAt = now
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        var percent = await RecalculateEnrollmentProgressAsync(enrollment, lesson.Id, cancellationToken);

        return Ok(new { message = "Đã đánh dấu hoàn thành bài học.", progressPercent = percent });
    }

    [HttpPost("incomplete")]
    public async Task<IActionResult> MarkIncomplete([FromBody] ProgressUpdateRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var lesson = await db.Lessons.FirstOrDefaultAsync(l => l.Id == request.LessonId, cancellationToken);
        if (lesson is null) return NotFound(new { message = "Bài học không tồn tại." });

        var existing = await db.LessonProgresses
            .FirstOrDefaultAsync(lp => lp.UserId == userId && lp.LessonId == request.LessonId, cancellationToken);

        if (existing is null) return NotFound(new { message = "Chưa có dữ liệu tiến độ." });

        existing.IsCompleted = false;
        existing.CompletedAt = null;
        existing.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var enrollment = await db.Enrollments.FirstOrDefaultAsync(
            e => e.UserId == userId && e.CourseId == lesson.CourseId, cancellationToken);
        var percent = await RecalculateEnrollmentProgressAsync(enrollment, lesson.Id, cancellationToken);

        return Ok(new { message = "Đã cập nhật trạng thái bài học.", progressPercent = percent });
    }

    [HttpPost("video-position")]
    public async Task<IActionResult> SaveVideoPosition([FromBody] VideoPositionRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var lesson = await db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == request.LessonId, cancellationToken);
        if (lesson is null) return NotFound();

        var enrollment = await db.Enrollments.FirstOrDefaultAsync(
            e => e.UserId == userId && e.CourseId == lesson.CourseId, cancellationToken);
        if (enrollment is null && !User.IsAdmin() && lesson.Course.InstructorId != userId)
            return Forbid();

        var now = DateTime.UtcNow;
        var existing = await db.LessonProgresses
            .FirstOrDefaultAsync(lp => lp.UserId == userId && lp.LessonId == request.LessonId, cancellationToken);

        if (existing is not null)
        {
            existing.LastPositionSeconds = Math.Max(0, request.PositionSeconds);
            existing.WatchedSeconds = Math.Max(existing.WatchedSeconds, request.WatchedSeconds ?? request.PositionSeconds);
            existing.UpdatedAt = now;
        }
        else
        {
            db.LessonProgresses.Add(new LessonProgress
            {
                UserId = userId,
                LessonId = request.LessonId,
                IsCompleted = false,
                LastPositionSeconds = Math.Max(0, request.PositionSeconds),
                WatchedSeconds = Math.Max(0, request.WatchedSeconds ?? request.PositionSeconds),
                UpdatedAt = now
            });
        }

        if (enrollment is not null)
        {
            enrollment.LastAccessedLessonId = lesson.Id;
            enrollment.LastAccessedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { lessonId = request.LessonId, positionSeconds = request.PositionSeconds });
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetStudentSummary(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var enrollments = await db.Enrollments
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .ToListAsync(cancellationToken);

        var totalWatchedSeconds = await db.LessonProgresses
            .AsNoTracking()
            .Where(lp => lp.UserId == userId)
            .SumAsync(lp => lp.WatchedSeconds, cancellationToken);

        var completedLessons = await db.LessonProgresses
            .AsNoTracking()
            .CountAsync(lp => lp.UserId == userId && lp.IsCompleted, cancellationToken);

        var quizAttempts = await db.QuizAttempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.IsCompleted)
            .ToListAsync(cancellationToken);

        var certificatesCount = await db.Certificates
            .AsNoTracking()
            .CountAsync(c => c.UserId == userId && !c.IsRevoked, cancellationToken);

        return Ok(new
        {
            enrolledCoursesCount = enrollments.Count,
            completedCoursesCount = enrollments.Count(e => e.ProgressPercent >= 100m),
            completedLessonsCount = completedLessons,
            totalWatchedMinutes = Math.Round(totalWatchedSeconds / 60.0, 1),
            averageProgressPercent = enrollments.Count > 0 ? Math.Round(enrollments.Average(e => e.ProgressPercent), 1) : 0m,
            quizAttemptsCount = quizAttempts.Count,
            quizPassRate = quizAttempts.Count > 0 ? Math.Round((double)quizAttempts.Count(a => a.Passed) / quizAttempts.Count * 100, 1) : 0,
            certificatesCount
        });
    }

    private async Task<decimal> RecalculateEnrollmentProgressAsync(Enrollment? enrollment, int lastLessonId, CancellationToken ct)
    {
        if (enrollment is null) return 0m;

        var publishedLessonIds = await db.Lessons
            .Where(l => l.CourseId == enrollment.CourseId && l.IsPublished)
            .Select(l => l.Id)
            .ToListAsync(ct);

        decimal percent = 0m;
        if (publishedLessonIds.Count > 0)
        {
            var completedCount = await db.LessonProgresses
                .CountAsync(lp => lp.UserId == enrollment.UserId && lp.IsCompleted && publishedLessonIds.Contains(lp.LessonId), ct);
            percent = Math.Round((decimal)completedCount / publishedLessonIds.Count * 100m, 2);
        }

        enrollment.ProgressPercent = percent;
        enrollment.LastAccessedLessonId = lastLessonId;
        enrollment.LastAccessedAt = DateTime.UtcNow;
        if (percent >= 100m && enrollment.CompletedAt is null)
            enrollment.CompletedAt = DateTime.UtcNow;
        else if (percent < 100m)
            enrollment.CompletedAt = null;

        await db.SaveChangesAsync(ct);
        return percent;
    }
}

public record ProgressUpdateRequest(int LessonId, int? LastPositionSeconds = null, int? WatchedSeconds = null);
public record VideoPositionRequest(int LessonId, int PositionSeconds, int? WatchedSeconds = null);
