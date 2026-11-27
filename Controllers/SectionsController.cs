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
public class SectionsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetByCourse([FromQuery] int courseId, CancellationToken cancellationToken)
    {
        if (courseId <= 0) return BadRequest(new { message = "courseId là bắt buộc." });

        var sections = await db.CourseSections
            .AsNoTracking()
            .Include(s => s.Lessons.OrderBy(l => l.Order))
            .Where(s => s.CourseId == courseId)
            .OrderBy(s => s.Order)
            .Select(s => new
            {
                s.Id,
                s.CourseId,
                s.Title,
                s.Description,
                s.Order,
                Lessons = s.Lessons.OrderBy(l => l.Order).Select(l => new
                {
                    l.Id,
                    l.Title,
                    l.DurationSeconds,
                    l.Order,
                    l.IsFreePreview,
                    l.IsPublished
                })
            })
            .ToListAsync(cancellationToken);

        return Ok(sections);
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSectionDto dto, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([dto.CourseId], cancellationToken);
        if (course is null) return NotFound(new { message = "Khóa học không tồn tại." });

        if (!User.IsAdmin() && course.InstructorId != User.GetUserId())
            return Forbid();

        var order = dto.Order > 0
            ? dto.Order
            : (await db.CourseSections.Where(s => s.CourseId == dto.CourseId).MaxAsync(s => (int?)s.Order, cancellationToken) ?? 0) + 1;

        var section = new CourseSection
        {
            CourseId = dto.CourseId,
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim(),
            Order = order,
            CreatedAt = DateTime.UtcNow
        };

        db.CourseSections.Add(section);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetByCourse), new { courseId = section.CourseId }, new
        {
            section.Id,
            section.CourseId,
            section.Title,
            section.Description,
            section.Order
        });
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSectionDto dto, CancellationToken cancellationToken)
    {
        var section = await db.CourseSections.Include(s => s.Course).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (section is null) return NotFound();

        if (!User.IsAdmin() && section.Course.InstructorId != User.GetUserId())
            return Forbid();

        section.Title = dto.Title.Trim();
        section.Description = dto.Description?.Trim();
        if (dto.Order > 0) section.Order = dto.Order;

        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { section.Id, section.CourseId, section.Title, section.Description, section.Order });
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPut("reorder")]
    public async Task<IActionResult> Reorder([FromBody] ReorderSectionsDto dto, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([dto.CourseId], cancellationToken);
        if (course is null) return NotFound();

        if (!User.IsAdmin() && course.InstructorId != User.GetUserId())
            return Forbid();

        var sections = await db.CourseSections.Where(s => s.CourseId == dto.CourseId).ToListAsync(cancellationToken);
        for (int i = 0; i < dto.SectionIds.Count; i++)
        {
            var sec = sections.FirstOrDefault(s => s.Id == dto.SectionIds[i]);
            if (sec is not null) sec.Order = i + 1;
        }

        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Đã cập nhật thứ tự chương học." });
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var section = await db.CourseSections.Include(s => s.Course).Include(s => s.Lessons).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (section is null) return NotFound();

        if (!User.IsAdmin() && section.Course.InstructorId != User.GetUserId())
            return Forbid();

        foreach (var lesson in section.Lessons)
        {
            lesson.SectionId = null;
        }

        db.CourseSections.Remove(section);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public class CreateSectionDto
{
    [Required]
    public int CourseId { get; set; }
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;
    [StringLength(1000)]
    public string? Description { get; set; }
    public int Order { get; set; }
}

public class UpdateSectionDto
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;
    [StringLength(1000)]
    public string? Description { get; set; }
    public int Order { get; set; }
}

public class ReorderSectionsDto
{
    [Required]
    public int CourseId { get; set; }
    [Required]
    public List<int> SectionIds { get; set; } = [];
}
