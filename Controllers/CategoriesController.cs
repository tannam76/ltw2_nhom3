using CourseManagement.Data;
using CourseManagement.Extensions;
using CourseManagement.Models;
using CourseManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController(
    AppDbContext db,
    IMemoryCache cache,
    IAuditService auditService) : ControllerBase
{
    private const string CategoriesCacheKey = "categories_public_list";

    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetAll([FromQuery] bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        if (!includeInactive && cache.TryGetValue(CategoriesCacheKey, out object? cached) && cached is not null)
        {
            return Ok(cached);
        }

        var query = db.Categories.AsNoTracking().AsQueryable();
        if (!includeInactive)
            query = query.Where(c => c.IsActive);

        var categories = await query
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Slug,
                c.Description,
                c.Icon,
                c.DisplayOrder,
                c.IsActive,
                c.CreatedAt,
                CourseCount = c.Courses.Count(course => course.Status == CourseStatus.Published)
            })
            .ToListAsync(cancellationToken);

        if (!includeInactive)
        {
            cache.Set(CategoriesCacheKey, categories, TimeSpan.FromMinutes(5));
        }

        return Ok(categories);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var category = await db.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Slug,
                c.Description,
                c.Icon,
                c.DisplayOrder,
                c.IsActive,
                c.CreatedAt,
                CourseCount = c.Courses.Count(course => course.Status == CourseStatus.Published)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return category is null ? NotFound(new { message = "Không tìm thấy danh mục." }) : Ok(category);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CategoryRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Tên danh mục không được để trống." });

        var name = request.Name.Trim();
        var exists = await db.Categories.AnyAsync(c => c.Name == name, cancellationToken);
        if (exists)
            return Conflict(new { message = "Danh mục đã tồn tại." });

        var slug = await EnsureUniqueSlugAsync(SlugHelper.GenerateSlug(name), null, cancellationToken);
        var category = new Category
        {
            Name = name,
            Slug = slug,
            Description = request.Description?.Trim(),
            Icon = string.IsNullOrWhiteSpace(request.Icon) ? "Folder" : request.Icon.Trim(),
            DisplayOrder = request.DisplayOrder ?? ((await db.Categories.MaxAsync(c => (int?)c.DisplayOrder, cancellationToken) ?? 0) + 1),
            IsActive = request.IsActive ?? true,
            CreatedAt = DateTime.UtcNow
        };

        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        cache.Remove(CategoriesCacheKey);

        await auditService.LogAsync("CreateCategory", "Category", category.Id.ToString(),
            $"Tạo danh mục '{category.Name}'", User.GetUserId(), User.GetUserEmail(), HttpContext, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = category.Id }, new
        {
            category.Id,
            category.Name,
            category.Slug,
            category.Description,
            category.Icon,
            category.DisplayOrder,
            category.IsActive,
            category.CreatedAt
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CategoryRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Tên danh mục không được để trống." });

        var category = await db.Categories.FindAsync([id], cancellationToken);
        if (category is null) return NotFound();

        var name = request.Name.Trim();
        var duplicate = await db.Categories.AnyAsync(c => c.Name == name && c.Id != id, cancellationToken);
        if (duplicate)
            return Conflict(new { message = "Tên danh mục đã được sử dụng." });

        category.Name = name;
        category.Slug = await EnsureUniqueSlugAsync(SlugHelper.GenerateSlug(name), id, cancellationToken);
        category.Description = request.Description?.Trim();
        if (!string.IsNullOrWhiteSpace(request.Icon)) category.Icon = request.Icon.Trim();
        if (request.DisplayOrder.HasValue) category.DisplayOrder = request.DisplayOrder.Value;
        if (request.IsActive.HasValue) category.IsActive = request.IsActive.Value;

        await db.SaveChangesAsync(cancellationToken);
        cache.Remove(CategoriesCacheKey);

        await auditService.LogAsync("UpdateCategory", "Category", id.ToString(),
            $"Cập nhật danh mục '{category.Name}'", User.GetUserId(), User.GetUserEmail(), HttpContext, cancellationToken);

        return Ok(new
        {
            category.Id,
            category.Name,
            category.Slug,
            category.Description,
            category.Icon,
            category.DisplayOrder,
            category.IsActive,
            category.CreatedAt
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FindAsync([id], cancellationToken);
        if (category is null) return NotFound();

        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
        cache.Remove(CategoriesCacheKey);

        await auditService.LogAsync("DeleteCategory", "Category", id.ToString(),
            $"Xóa danh mục '{category.Name}'", User.GetUserId(), User.GetUserEmail(), HttpContext, cancellationToken);

        return NoContent();
    }

    private async Task<string> EnsureUniqueSlugAsync(string baseSlug, int? excludeId, CancellationToken ct)
    {
        var slug = baseSlug;
        int suffix = 1;
        while (await db.Categories.AnyAsync(c => c.Slug == slug && (!excludeId.HasValue || c.Id != excludeId.Value), ct))
        {
            slug = $"{baseSlug}-{suffix++}";
        }
        return slug;
    }
}

public record CategoryRequest(
    string Name,
    string? Description = null,
    string? Icon = null,
    int? DisplayOrder = null,
    bool? IsActive = null);
