using CourseManagement.Data;
using CourseManagement.DTOs.Common;
using CourseManagement.DTOs.Course;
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
public class CoursesController(
    AppDbContext db,
    IMemoryCache cache,
    INotificationService notifications,
    IAuditService auditService) : ControllerBase
{
    private const string HomeCacheKey = "courses_home_summary";

    [HttpGet("home")]
    public async Task<IActionResult> GetHomeData(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(HomeCacheKey, out object? cached) && cached is not null)
            return Ok(cached);

        var publishedQuery = db.Courses
            .AsNoTracking()
            .Include(c => c.Instructor)
            .Include(c => c.Category)
            .Include(c => c.Lessons)
            .Where(c => c.Status == CourseStatus.Published);

        var featured = await publishedQuery
            .Where(c => c.IsFeatured)
            .OrderByDescending(c => c.EnrollmentCount)
            .Take(8)
            .Select(c => ToDto(c))
            .ToListAsync(cancellationToken);

        var newest = await publishedQuery
            .OrderByDescending(c => c.PublishedAt ?? c.CreatedAt)
            .Take(8)
            .Select(c => ToDto(c))
            .ToListAsync(cancellationToken);

        var topRated = await publishedQuery
            .OrderByDescending(c => c.AverageRating)
            .ThenByDescending(c => c.ReviewCount)
            .Take(8)
            .Select(c => ToDto(c))
            .ToListAsync(cancellationToken);

        var categories = await db.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Slug,
                c.Description,
                c.Icon,
                CourseCount = c.Courses.Count(course => course.Status == CourseStatus.Published)
            })
            .ToListAsync(cancellationToken);

        var instructors = await db.Users
            .AsNoTracking()
            .Where(u => u.Role == "Instructor" && !u.IsLocked)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.AvatarUrl,
                u.Headline,
                u.Bio,
                CourseCount = u.CoursesTeaching.Count(c => c.Status == CourseStatus.Published),
                TotalStudents = u.CoursesTeaching.Where(c => c.Status == CourseStatus.Published).Sum(c => c.EnrollmentCount),
                AverageRating = u.CoursesTeaching.Where(c => c.Status == CourseStatus.Published && c.ReviewCount > 0).Any()
                    ? Math.Round(u.CoursesTeaching.Where(c => c.Status == CourseStatus.Published && c.ReviewCount > 0).Average(c => c.AverageRating), 2)
                    : 5.0m
            })
            .OrderByDescending(i => i.TotalStudents)
            .Take(6)
            .ToListAsync(cancellationToken);

        var testimonials = await db.Reviews
            .AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.Course)
            .Where(r => r.IsVisible && r.Rating >= 4 && !string.IsNullOrEmpty(r.Comment))
            .OrderByDescending(r => r.CreatedAt)
            .Take(6)
            .Select(r => new
            {
                r.Id,
                StudentName = r.User.FullName,
                StudentAvatar = r.User.AvatarUrl,
                r.Rating,
                r.Comment,
                CourseId = r.CourseId,
                CourseTitle = r.Course.Title,
                r.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var stats = new
        {
            TotalCourses = await db.Courses.CountAsync(c => c.Status == CourseStatus.Published, cancellationToken),
            TotalStudents = await db.Users.CountAsync(u => u.Role == "Student", cancellationToken),
            TotalInstructors = await db.Users.CountAsync(u => u.Role == "Instructor", cancellationToken),
            TotalEnrollments = await db.Enrollments.CountAsync(cancellationToken),
            TotalCertificates = await db.Certificates.CountAsync(c => !c.IsRevoked, cancellationToken)
        };

        var payload = new
        {
            featuredCourses = featured,
            newestCourses = newest,
            topRatedCourses = topRated,
            categories,
            instructors,
            testimonials,
            stats
        };

        cache.Set(HomeCacheKey, payload, TimeSpan.FromSeconds(45));
        return Ok(payload);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<CourseDto>>> GetAll(
        [FromQuery] CourseQueryParameters queryParams,
        CancellationToken cancellationToken)
    {
        var pageNumber = Math.Max(1, queryParams.PageNumber);
        var pageSize = Math.Clamp(queryParams.PageSize, 1, 50);

        var query = db.Courses
            .AsNoTracking()
            .Include(c => c.Instructor)
            .Include(c => c.Category)
            .Include(c => c.Lessons)
            .Where(c => c.Status == CourseStatus.Published)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(queryParams.Search))
        {
            var term = queryParams.Search.Trim().ToLower();
            query = query.Where(c =>
                c.Title.ToLower().Contains(term) ||
                (c.ShortDescription != null && c.ShortDescription.ToLower().Contains(term)) ||
                c.Description.ToLower().Contains(term) ||
                c.Instructor.FullName.ToLower().Contains(term));
        }

        if (queryParams.CategoryId.HasValue)
            query = query.Where(c => c.CategoryId == queryParams.CategoryId.Value);

        if (!string.IsNullOrWhiteSpace(queryParams.CategorySlug))
            query = query.Where(c => c.Category != null && c.Category.Slug == queryParams.CategorySlug.Trim());

        if (queryParams.IsFree == true)
            query = query.Where(c => (c.DiscountPrice ?? c.Price) == 0);
        else if (queryParams.IsFree == false)
            query = query.Where(c => (c.DiscountPrice ?? c.Price) > 0);

        if (queryParams.MinPrice.HasValue)
            query = query.Where(c => (c.DiscountPrice ?? c.Price) >= queryParams.MinPrice.Value);

        if (queryParams.MaxPrice.HasValue)
            query = query.Where(c => (c.DiscountPrice ?? c.Price) <= queryParams.MaxPrice.Value);

        if (!string.IsNullOrWhiteSpace(queryParams.Level) &&
            Enum.TryParse<CourseLevel>(queryParams.Level, ignoreCase: true, out var parsedLevel))
        {
            query = query.Where(c => c.Level == parsedLevel);
        }

        if (queryParams.MinRating.HasValue)
            query = query.Where(c => c.AverageRating >= queryParams.MinRating.Value);

        var ordered = queryParams.SortBy?.Trim().ToLowerInvariant() switch
        {
            "price_asc" => query.OrderBy(c => c.DiscountPrice ?? c.Price).ThenByDescending(c => c.Id),
            "price_desc" => query.OrderByDescending(c => c.DiscountPrice ?? c.Price).ThenByDescending(c => c.Id),
            "popular" => query.OrderByDescending(c => c.EnrollmentCount).ThenByDescending(c => c.AverageRating),
            "rating" => query.OrderByDescending(c => c.AverageRating).ThenByDescending(c => c.ReviewCount),
            _ => query.OrderByDescending(c => c.PublishedAt ?? c.CreatedAt).ThenByDescending(c => c.Id)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await ordered
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(c => ToDto(c))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResult<CourseDto>(items, totalCount, pageNumber, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var course = await db.Courses
            .AsNoTracking()
            .Include(c => c.Instructor)
            .Include(c => c.Category)
            .Include(c => c.Sections.OrderBy(s => s.Order))
            .Include(c => c.Lessons.OrderBy(l => l.Order))
                .ThenInclude(l => l.Resources)
            .Include(c => c.Lessons)
                .ThenInclude(l => l.Quizzes)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (course is null)
            return NotFound(new { message = "Không tìm thấy khóa học." });

        return await BuildDetailResponseAsync(course, cancellationToken);
    }

    [HttpGet("slug/{slug}")]
    public async Task<ActionResult<CourseDetailDto>> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var course = await db.Courses
            .AsNoTracking()
            .Include(c => c.Instructor)
            .Include(c => c.Category)
            .Include(c => c.Sections.OrderBy(s => s.Order))
            .Include(c => c.Lessons.OrderBy(l => l.Order))
                .ThenInclude(l => l.Resources)
            .Include(c => c.Lessons)
                .ThenInclude(l => l.Quizzes)
            .FirstOrDefaultAsync(c => c.Slug == slug, cancellationToken);

        if (course is null)
            return NotFound(new { message = "Không tìm thấy khóa học." });

        return await BuildDetailResponseAsync(course, cancellationToken);
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPost]
    public async Task<ActionResult<CourseDto>> Create([FromBody] CreateCourseDto dto, CancellationToken cancellationToken)
    {
        var currentUserId = User.GetUserId();
        var instructorId = User.IsAdmin() && dto.InstructorId.HasValue
            ? dto.InstructorId.Value
            : currentUserId;

        var instructor = await db.Users.FindAsync([instructorId], cancellationToken);
        if (instructor is null)
            return BadRequest(new { message = "Giảng viên không tồn tại." });

        if (dto.DiscountPrice.HasValue && dto.DiscountPrice.Value > dto.Price)
            return BadRequest(new { message = "Giá khuyến mãi không thể lớn hơn giá gốc." });

        var slug = await EnsureUniqueSlugAsync(SlugHelper.GenerateSlug(dto.Title), null, cancellationToken);

        var course = new Course
        {
            Title = dto.Title.Trim(),
            Slug = slug,
            ShortDescription = dto.ShortDescription?.Trim(),
            Description = dto.Description.Trim(),
            ThumbnailUrl = dto.ThumbnailUrl?.Trim(),
            PreviewVideoUrl = dto.PreviewVideoUrl?.Trim(),
            InstructorId = instructorId,
            CategoryId = dto.CategoryId,
            Price = dto.Price,
            DiscountPrice = dto.DiscountPrice,
            Level = dto.Level,
            Language = string.IsNullOrWhiteSpace(dto.Language) ? "Tiếng Việt" : dto.Language.Trim(),
            Requirements = dto.Requirements?.Trim(),
            LearningObjectives = dto.LearningObjectives?.Trim(),
            Status = CourseStatus.Draft,
            IsPublished = false,
            CreatedAt = DateTime.UtcNow
        };

        db.Courses.Add(course);
        await db.SaveChangesAsync(cancellationToken);

        await db.Entry(course).Reference(c => c.Instructor).LoadAsync(cancellationToken);
        await db.Entry(course).Reference(c => c.Category).LoadAsync(cancellationToken);

        await auditService.LogAsync("CreateCourse", "Course", course.Id.ToString(),
            $"Tạo khóa học bản nháp '{course.Title}'", currentUserId, User.GetUserEmail(), HttpContext, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = course.Id }, ToDto(course));
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<CourseDto>> Update(int id, [FromBody] UpdateCourseDto dto, CancellationToken cancellationToken)
    {
        var course = await db.Courses
            .Include(c => c.Instructor)
            .Include(c => c.Category)
            .Include(c => c.Lessons)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (course is null) return NotFound();

        var currentUserId = User.GetUserId();
        if (!User.IsAdmin() && course.InstructorId != currentUserId)
            return Forbid();

        if (dto.DiscountPrice.HasValue && dto.DiscountPrice.Value > dto.Price)
            return BadRequest(new { message = "Giá khuyến mãi không thể lớn hơn giá gốc." });

        course.Title = dto.Title.Trim();
        course.Slug = await EnsureUniqueSlugAsync(SlugHelper.GenerateSlug(dto.Title), id, cancellationToken);
        course.ShortDescription = dto.ShortDescription?.Trim();
        course.Description = dto.Description.Trim();
        course.ThumbnailUrl = dto.ThumbnailUrl?.Trim();
        course.PreviewVideoUrl = dto.PreviewVideoUrl?.Trim();
        course.CategoryId = dto.CategoryId;
        course.Price = dto.Price;
        course.DiscountPrice = dto.DiscountPrice;
        course.Level = dto.Level;
        course.Language = string.IsNullOrWhiteSpace(dto.Language) ? "Tiếng Việt" : dto.Language.Trim();
        course.Requirements = dto.Requirements?.Trim();
        course.LearningObjectives = dto.LearningObjectives?.Trim();
        course.UpdatedAt = DateTime.UtcNow;

        if (User.IsAdmin() && dto.IsPublished.HasValue)
        {
            course.IsPublished = dto.IsPublished.Value;
            course.Status = dto.IsPublished.Value ? CourseStatus.Published : CourseStatus.Draft;
            if (dto.IsPublished.Value && course.PublishedAt is null)
                course.PublishedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
        cache.Remove(HomeCacheKey);

        return Ok(ToDto(course));
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPost("{id:int}/submit-review")]
    public async Task<IActionResult> SubmitForReview(int id, CancellationToken cancellationToken)
    {
        var course = await db.Courses.Include(c => c.Lessons).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound();

        var currentUserId = User.GetUserId();
        if (!User.IsAdmin() && course.InstructorId != currentUserId)
            return Forbid();

        if (course.Status is not (CourseStatus.Draft or CourseStatus.Rejected))
            return BadRequest(new { message = "Chỉ khóa học ở trạng thái Bản nháp hoặc Bị từ chối mới có thể gửi duyệt." });

        if (!course.Lessons.Any())
            return BadRequest(new { message = "Khóa học cần có ít nhất 1 bài học trước khi gửi duyệt." });

        course.Status = CourseStatus.PendingReview;
        course.RejectionReason = null;
        course.IsPublished = false;
        course.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var adminIds = await db.Users.Where(u => u.Role == "Admin").Select(u => u.Id).ToListAsync(cancellationToken);
        await notifications.NotifyManyAsync(
            adminIds,
            "Khóa học mới chờ duyệt",
            $"Khóa học '{course.Title}' vừa được gửi yêu cầu xét duyệt xuất bản.",
            "Course",
            "/admin/courses",
            cancellationToken);

        await auditService.LogAsync("SubmitCourseReview", "Course", id.ToString(),
            $"Gửi duyệt khóa học '{course.Title}'", currentUserId, User.GetUserEmail(), HttpContext, cancellationToken);

        return Ok(new { message = "Đã gửi yêu cầu duyệt khóa học thành công.", status = course.Status.ToString() });
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPatch("{id:int}/archive")]
    public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([id], cancellationToken);
        if (course is null) return NotFound();

        if (!User.IsAdmin() && course.InstructorId != User.GetUserId())
            return Forbid();

        course.Status = CourseStatus.Archived;
        course.IsPublished = false;
        course.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        cache.Remove(HomeCacheKey);

        return Ok(new { message = "Đã lưu trữ khóa học.", status = course.Status.ToString() });
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/publish")]
    public async Task<IActionResult> TogglePublish(int id, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([id], cancellationToken);
        if (course is null) return NotFound();

        course.IsPublished = !course.IsPublished;
        course.Status = course.IsPublished ? CourseStatus.Published : CourseStatus.Archived;
        if (course.IsPublished && course.PublishedAt is null)
            course.PublishedAt = DateTime.UtcNow;
        course.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        cache.Remove(HomeCacheKey);

        return Ok(new { isPublished = course.IsPublished, status = course.Status.ToString() });
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([id], cancellationToken);
        if (course is null) return NotFound();

        if (!User.IsAdmin() && course.InstructorId != User.GetUserId())
            return Forbid();

        var hasEnrollments = await db.Enrollments.AnyAsync(e => e.CourseId == id, cancellationToken);
        if (hasEnrollments)
            return BadRequest(new { message = "Không thể xóa khóa học đã có học viên đăng ký. Vui lòng chuyển sang trạng thái Lưu trữ (Archived)." });

        db.Courses.Remove(course);
        await db.SaveChangesAsync(cancellationToken);
        cache.Remove(HomeCacheKey);

        await auditService.LogAsync("DeleteCourse", "Course", id.ToString(),
            $"Xóa khóa học '{course.Title}'", User.GetUserId(), User.GetUserEmail(), HttpContext, cancellationToken);

        return NoContent();
    }

    private async Task<ActionResult<CourseDetailDto>> BuildDetailResponseAsync(Course course, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var isOwnerOrAdmin = User.IsAdmin() || (userId > 0 && course.InstructorId == userId);

        if (course.Status != CourseStatus.Published && !isOwnerOrAdmin)
        {
            var isEnrolledUnpublished = userId > 0 && await db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == course.Id, ct);
            if (!isEnrolledUnpublished)
                return NotFound(new { message = "Khóa học chưa được xuất bản." });
        }

        var enrollment = userId > 0
            ? await db.Enrollments.AsNoTracking().FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == course.Id, ct)
            : null;
        var inWishlist = userId > 0 && await db.Wishlists.AnyAsync(w => w.UserId == userId && w.CourseId == course.Id, ct);

        var instructorCoursesCount = await db.Courses.CountAsync(c => c.InstructorId == course.InstructorId && c.Status == CourseStatus.Published, ct);
        var instructorStudentsCount = await db.Courses
            .Where(c => c.InstructorId == course.InstructorId && c.Status == CourseStatus.Published)
            .SumAsync(c => c.EnrollmentCount, ct);

        var recentReviews = await db.Reviews
            .AsNoTracking()
            .Include(r => r.User)
            .Where(r => r.CourseId == course.Id && r.IsVisible)
            .OrderByDescending(r => r.CreatedAt)
            .Take(10)
            .Select(r => new CourseReviewDto
            {
                Id = r.Id,
                UserId = r.UserId,
                UserName = r.User.FullName,
                UserAvatarUrl = r.User.AvatarUrl,
                Rating = r.Rating,
                Comment = r.Comment,
                IsVisible = r.IsVisible,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync(ct);

        var relatedCourses = await db.Courses
            .AsNoTracking()
            .Include(c => c.Instructor)
            .Include(c => c.Category)
            .Include(c => c.Lessons)
            .Where(c => c.Status == CourseStatus.Published && c.Id != course.Id &&
                        (course.CategoryId == null || c.CategoryId == course.CategoryId))
            .OrderByDescending(c => c.EnrollmentCount)
            .Take(4)
            .Select(c => ToDto(c))
            .ToListAsync(ct);

        var sections = course.Sections.OrderBy(s => s.Order).Select(s => new CourseSectionDto
        {
            Id = s.Id,
            CourseId = s.CourseId,
            Title = s.Title,
            Description = s.Description,
            Order = s.Order,
            Lessons = course.Lessons
                .Where(l => l.SectionId == s.Id && (l.IsPublished || isOwnerOrAdmin))
                .OrderBy(l => l.Order)
                .Select(l => new CourseLessonSummaryDto
                {
                    Id = l.Id,
                    SectionId = l.SectionId,
                    Title = l.Title,
                    DurationSeconds = l.DurationSeconds,
                    Order = l.Order,
                    IsFreePreview = l.IsFreePreview,
                    IsPublished = l.IsPublished,
                    HasQuiz = l.Quizzes.Any(q => q.IsPublished),
                    ResourceCount = l.Resources.Count
                })
                .ToList()
        }).ToList();

        // Any lessons without a section fall back into a default section
        var unsectioned = course.Lessons
            .Where(l => l.SectionId == null && (l.IsPublished || isOwnerOrAdmin))
            .OrderBy(l => l.Order)
            .ToList();
        if (unsectioned.Count > 0)
        {
            sections.Add(new CourseSectionDto
            {
                Id = 0,
                CourseId = course.Id,
                Title = "Bài học bổ sung",
                Order = sections.Count + 1,
                Lessons = unsectioned.Select(l => new CourseLessonSummaryDto
                {
                    Id = l.Id,
                    SectionId = l.SectionId,
                    Title = l.Title,
                    DurationSeconds = l.DurationSeconds,
                    Order = l.Order,
                    IsFreePreview = l.IsFreePreview,
                    IsPublished = l.IsPublished,
                    HasQuiz = l.Quizzes.Any(q => q.IsPublished),
                    ResourceCount = l.Resources.Count
                }).ToList()
            });
        }

        var detail = new CourseDetailDto
        {
            Id = course.Id,
            Title = course.Title,
            Slug = course.Slug,
            ShortDescription = course.ShortDescription,
            Description = course.Description,
            ThumbnailUrl = course.ThumbnailUrl,
            PreviewVideoUrl = course.PreviewVideoUrl,
            InstructorId = course.InstructorId,
            InstructorName = course.Instructor?.FullName ?? string.Empty,
            InstructorAvatarUrl = course.Instructor?.AvatarUrl,
            InstructorHeadline = course.Instructor?.Headline,
            InstructorBio = course.Instructor?.Bio,
            InstructorTotalCourses = instructorCoursesCount,
            InstructorTotalStudents = instructorStudentsCount,
            CategoryId = course.CategoryId,
            CategoryName = course.Category?.Name,
            Price = course.Price,
            DiscountPrice = course.DiscountPrice,
            Level = course.Level.ToString(),
            Language = course.Language,
            Requirements = course.Requirements,
            LearningObjectives = course.LearningObjectives,
            Status = course.Status.ToString(),
            RejectionReason = isOwnerOrAdmin ? course.RejectionReason : null,
            IsPublished = course.IsPublished,
            IsFeatured = course.IsFeatured,
            TotalDurationMinutes = course.TotalDurationMinutes,
            AverageRating = course.AverageRating,
            ReviewCount = course.ReviewCount,
            EnrollmentCount = course.EnrollmentCount,
            LessonCount = course.Lessons.Count,
            CreatedAt = course.CreatedAt,
            PublishedAt = course.PublishedAt,
            IsEnrolled = enrollment is not null,
            IsInWishlist = inWishlist,
            ProgressPercent = enrollment?.ProgressPercent ?? 0m,
            Sections = sections,
            RecentReviews = recentReviews,
            RelatedCourses = relatedCourses
        };

        return Ok(detail);
    }

    private async Task<string> EnsureUniqueSlugAsync(string baseSlug, int? excludeId, CancellationToken ct)
    {
        var slug = baseSlug;
        int suffix = 1;
        while (await db.Courses.AnyAsync(c => c.Slug == slug && (!excludeId.HasValue || c.Id != excludeId.Value), ct))
        {
            slug = $"{baseSlug}-{suffix++}";
        }
        return slug;
    }

    public static CourseDto ToDto(Course c) => new()
    {
        Id = c.Id,
        Title = c.Title,
        Slug = c.Slug,
        ShortDescription = c.ShortDescription,
        Description = c.Description,
        ThumbnailUrl = c.ThumbnailUrl,
        PreviewVideoUrl = c.PreviewVideoUrl,
        InstructorId = c.InstructorId,
        InstructorName = c.Instructor?.FullName ?? string.Empty,
        InstructorAvatarUrl = c.Instructor?.AvatarUrl,
        InstructorHeadline = c.Instructor?.Headline,
        CategoryId = c.CategoryId,
        CategoryName = c.Category?.Name,
        Price = c.Price,
        DiscountPrice = c.DiscountPrice,
        Level = c.Level.ToString(),
        Language = c.Language,
        Requirements = c.Requirements,
        LearningObjectives = c.LearningObjectives,
        Status = c.Status.ToString(),
        RejectionReason = c.RejectionReason,
        IsPublished = c.IsPublished,
        IsFeatured = c.IsFeatured,
        TotalDurationMinutes = c.TotalDurationMinutes,
        AverageRating = c.AverageRating,
        ReviewCount = c.ReviewCount,
        EnrollmentCount = c.EnrollmentCount,
        LessonCount = c.Lessons?.Count ?? 0,
        CreatedAt = c.CreatedAt,
        PublishedAt = c.PublishedAt
    };
}
