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
public class WishlistController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMyWishlist(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var items = await db.Wishlists
            .AsNoTracking()
            .Include(w => w.Course).ThenInclude(c => c.Instructor)
            .Include(w => w.Course).ThenInclude(c => c.Category)
            .Include(w => w.Course).ThenInclude(c => c.Lessons)
            .Where(w => w.UserId == userId && w.Course.Status == CourseStatus.Published)
            .OrderByDescending(w => w.AddedAt)
            .Select(w => new
            {
                w.Id,
                w.CourseId,
                w.AddedAt,
                Course = CoursesController.ToDto(w.Course)
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpPost("toggle")]
    public async Task<IActionResult> Toggle([FromBody] WishlistRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var existing = await db.Wishlists
            .FirstOrDefaultAsync(w => w.UserId == userId && w.CourseId == request.CourseId, cancellationToken);

        if (existing is not null)
        {
            db.Wishlists.Remove(existing);
            await db.SaveChangesAsync(cancellationToken);
            return Ok(new { inWishlist = false, message = "Đã xóa khỏi danh sách yêu thích." });
        }

        var courseExists = await db.Courses.AnyAsync(c => c.Id == request.CourseId && c.Status == CourseStatus.Published, cancellationToken);
        if (!courseExists) return NotFound(new { message = "Khóa học không tồn tại." });

        db.Wishlists.Add(new Wishlist
        {
            UserId = userId,
            CourseId = request.CourseId,
            AddedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { inWishlist = true, message = "Đã thêm vào danh sách yêu thích." });
    }

    [HttpDelete("{courseId:int}")]
    public async Task<IActionResult> Remove(int courseId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var existing = await db.Wishlists
            .FirstOrDefaultAsync(w => w.UserId == userId && w.CourseId == courseId, cancellationToken);
        if (existing is null) return NotFound();

        db.Wishlists.Remove(existing);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public record WishlistRequest(int CourseId);
