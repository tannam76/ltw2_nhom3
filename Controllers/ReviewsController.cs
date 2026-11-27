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
public class ReviewsController(AppDbContext db) : ControllerBase
{
    [HttpGet("course/{courseId:int}")]
    public async Task<IActionResult> GetByCourse(int courseId, CancellationToken cancellationToken)
    {
        var reviews = await db.Reviews
            .AsNoTracking()
            .Include(r => r.User)
            .Where(r => r.CourseId == courseId && r.IsVisible)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.Id,
                r.UserId,
                UserName = r.User.FullName,
                UserAvatarUrl = r.User.AvatarUrl,
                r.CourseId,
                r.Rating,
                r.Comment,
                r.CreatedAt,
                r.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        var breakdown = Enumerable.Range(1, 5)
            .ToDictionary(star => star, star => reviews.Count(r => r.Rating == star));

        return Ok(new
        {
            averageRating = reviews.Count > 0 ? Math.Round(reviews.Average(r => r.Rating), 2) : 0,
            totalCount = reviews.Count,
            breakdown,
            items = reviews
        });
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> UpsertReview([FromBody] CreateReviewDto dto, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var isEnrolled = await db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == dto.CourseId, cancellationToken);
        if (!isEnrolled && !User.IsAdmin())
            return Forbid();

        var existing = await db.Reviews.FirstOrDefaultAsync(r => r.UserId == userId && r.CourseId == dto.CourseId, cancellationToken);
        if (existing is not null)
        {
            existing.Rating = dto.Rating;
            existing.Comment = dto.Comment?.Trim();
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            existing = new Review
            {
                UserId = userId,
                CourseId = dto.CourseId,
                Rating = dto.Rating,
                Comment = dto.Comment?.Trim(),
                IsVisible = true,
                CreatedAt = DateTime.UtcNow
            };
            db.Reviews.Add(existing);
        }

        await db.SaveChangesAsync(cancellationToken);
        await RecalculateCourseRatingAsync(dto.CourseId, cancellationToken);

        return Ok(new
        {
            existing.Id,
            existing.CourseId,
            existing.Rating,
            existing.Comment,
            existing.CreatedAt,
            existing.UpdatedAt
        });
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var review = await db.Reviews.FindAsync([id], cancellationToken);
        if (review is null) return NotFound();

        if (!User.IsAdmin() && review.UserId != User.GetUserId())
            return Forbid();

        var courseId = review.CourseId;
        db.Reviews.Remove(review);
        await db.SaveChangesAsync(cancellationToken);
        await RecalculateCourseRatingAsync(courseId, cancellationToken);

        return NoContent();
    }

    private async Task RecalculateCourseRatingAsync(int courseId, CancellationToken ct)
    {
        var course = await db.Courses.FindAsync([courseId], ct);
        if (course is null) return;

        var visibleReviews = await db.Reviews
            .Where(r => r.CourseId == courseId && r.IsVisible)
            .Select(r => r.Rating)
            .ToListAsync(ct);

        course.ReviewCount = visibleReviews.Count;
        course.AverageRating = visibleReviews.Count > 0 ? Math.Round((decimal)visibleReviews.Average(), 2) : 0m;
        await db.SaveChangesAsync(ct);
    }
}

public class CreateReviewDto
{
    [Required]
    public int CourseId { get; set; }
    [Range(1, 5)]
    public int Rating { get; set; }
    [StringLength(2000)]
    public string? Comment { get; set; }
}
