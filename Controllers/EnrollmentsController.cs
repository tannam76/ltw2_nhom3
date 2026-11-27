using CourseManagement.Data;
using CourseManagement.Extensions;
using CourseManagement.Models;
using CourseManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EnrollmentsController(
    AppDbContext db,
    INotificationService notifications) : ControllerBase
{
    [HttpGet("my")]
    public async Task<IActionResult> GetMyEnrollments(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var enrollments = await db.Enrollments
            .AsNoTracking()
            .Include(e => e.Course).ThenInclude(c => c.Instructor)
            .Include(e => e.Course).ThenInclude(c => c.Category)
            .Include(e => e.Course).ThenInclude(c => c.Lessons)
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.LastAccessedAt ?? e.EnrolledAt)
            .ToListAsync(cancellationToken);

        var certByCourse = await db.Certificates
            .AsNoTracking()
            .Where(c => c.UserId == userId && !c.IsRevoked)
            .ToDictionaryAsync(c => c.CourseId, c => c.CertificateCode, cancellationToken);

        var result = enrollments.Select(e => new
        {
            e.Id,
            e.UserId,
            e.CourseId,
            e.EnrolledAt,
            e.CompletedAt,
            e.ProgressPercent,
            e.LastAccessedLessonId,
            e.LastAccessedAt,
            CertificateCode = certByCourse.GetValueOrDefault(e.CourseId),
            Course = new
            {
                e.Course.Id,
                e.Course.Title,
                e.Course.Slug,
                e.Course.ShortDescription,
                e.Course.ThumbnailUrl,
                e.Course.Level,
                CategoryName = e.Course.Category?.Name,
                InstructorName = e.Course.Instructor.FullName,
                LessonCount = e.Course.Lessons.Count(l => l.IsPublished),
                e.Course.TotalDurationMinutes
            }
        });

        return Ok(result);
    }

    [HttpGet("check")]
    public async Task<IActionResult> Check([FromQuery] int courseId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var enrollment = await db.Enrollments
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId, cancellationToken);

        return Ok(new
        {
            enrolled = enrollment is not null,
            progressPercent = enrollment?.ProgressPercent ?? 0m,
            lastAccessedLessonId = enrollment?.LastAccessedLessonId
        });
    }

    [HttpPost("free")]
    public async Task<IActionResult> EnrollFree([FromBody] EnrollCourseRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var course = await db.Courses.FirstOrDefaultAsync(
            c => c.Id == request.CourseId && c.Status == CourseStatus.Published,
            cancellationToken);

        if (course is null)
            return NotFound(new { message = "Khóa học không tồn tại hoặc chưa được xuất bản." });

        var effectivePrice = course.DiscountPrice ?? course.Price;
        if (effectivePrice > 0)
            return BadRequest(new { message = "Khóa học trả phí cần thanh toán qua giỏ hàng/đơn hàng trước khi kích hoạt." });

        var alreadyEnrolled = await db.Enrollments
            .AnyAsync(e => e.UserId == userId && e.CourseId == request.CourseId, cancellationToken);
        if (alreadyEnrolled)
            return Conflict(new { message = "Bạn đã đăng ký khóa học này trước đó." });

        var enrollment = new Enrollment
        {
            UserId = userId,
            CourseId = course.Id,
            EnrolledAt = DateTime.UtcNow,
            ProgressPercent = 0m
        };

        db.Enrollments.Add(enrollment);
        course.EnrollmentCount++;
        await db.SaveChangesAsync(cancellationToken);

        await notifications.NotifyAsync(
            userId,
            "Đăng ký khóa học thành công",
            $"Bạn đã đăng ký thành công khóa học miễn phí '{course.Title}'. Chúc bạn học tốt!",
            "Success",
            $"/learn/{course.Id}",
            cancellationToken);

        return Ok(new
        {
            enrollment.Id,
            enrollment.UserId,
            enrollment.CourseId,
            enrollment.EnrolledAt,
            enrollment.ProgressPercent
        });
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpGet("course/{courseId:int}")]
    public async Task<IActionResult> GetByCourse(int courseId, CancellationToken cancellationToken)
    {
        var course = await db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();

        if (!User.IsAdmin() && course.InstructorId != User.GetUserId())
            return Forbid();

        var enrollments = await db.Enrollments
            .AsNoTracking()
            .Include(e => e.User)
            .Where(e => e.CourseId == courseId)
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new
            {
                e.Id,
                e.UserId,
                e.CourseId,
                e.EnrolledAt,
                e.CompletedAt,
                e.ProgressPercent,
                e.LastAccessedAt,
                User = new { e.User.Id, e.User.FullName, e.User.Email, e.User.AvatarUrl }
            })
            .ToListAsync(cancellationToken);

        return Ok(enrollments);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Unenroll(int id, CancellationToken cancellationToken)
    {
        var enrollment = await db.Enrollments.FindAsync([id], cancellationToken);
        if (enrollment is null) return NotFound();

        db.Enrollments.Remove(enrollment);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public record EnrollCourseRequest(int CourseId);
