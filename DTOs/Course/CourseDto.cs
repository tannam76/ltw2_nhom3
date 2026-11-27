using System.ComponentModel.DataAnnotations;
using CourseManagement.Models;

namespace CourseManagement.DTOs.Course;

public class CourseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string? PreviewVideoUrl { get; set; }
    public int InstructorId { get; set; }
    public string InstructorName { get; set; } = string.Empty;
    public string? InstructorAvatarUrl { get; set; }
    public string? InstructorHeadline { get; set; }
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public decimal Price { get; set; }
    public decimal? DiscountPrice { get; set; }
    public decimal EffectivePrice => DiscountPrice ?? Price;
    public string Level { get; set; } = string.Empty;
    public string Language { get; set; } = string.Empty;
    public string? Requirements { get; set; }
    public string? LearningObjectives { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
    public bool IsPublished { get; set; }
    public bool IsFeatured { get; set; }
    public int TotalDurationMinutes { get; set; }
    public decimal AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public int EnrollmentCount { get; set; }
    public int LessonCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
}

public class CourseDetailDto : CourseDto
{
    public string? InstructorBio { get; set; }
    public int InstructorTotalCourses { get; set; }
    public int InstructorTotalStudents { get; set; }
    public bool IsEnrolled { get; set; }
    public bool IsInWishlist { get; set; }
    public decimal ProgressPercent { get; set; }
    public List<CourseSectionDto> Sections { get; set; } = [];
    public List<CourseReviewDto> RecentReviews { get; set; } = [];
    public List<CourseDto> RelatedCourses { get; set; } = [];
}

public class CourseSectionDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Order { get; set; }
    public List<CourseLessonSummaryDto> Lessons { get; set; } = [];
}

public class CourseLessonSummaryDto
{
    public int Id { get; set; }
    public int? SectionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int DurationSeconds { get; set; }
    public int Order { get; set; }
    public bool IsFreePreview { get; set; }
    public bool IsPublished { get; set; }
    public bool HasQuiz { get; set; }
    public int ResourceCount { get; set; }
}

public class CourseReviewDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? UserAvatarUrl { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public bool IsVisible { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CourseQueryParameters
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 12;
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string? CategorySlug { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool? IsFree { get; set; }
    public string? Level { get; set; }
    public decimal? MinRating { get; set; }
    public string? SortBy { get; set; } = "newest";
}

public class CreateCourseDto
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ShortDescription { get; set; }

    [Required, StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ThumbnailUrl { get; set; }

    [StringLength(500)]
    public string? PreviewVideoUrl { get; set; }

    public int? CategoryId { get; set; }

    [Range(0, 100000000)]
    public decimal Price { get; set; }

    [Range(0, 100000000)]
    public decimal? DiscountPrice { get; set; }

    public CourseLevel Level { get; set; } = CourseLevel.Beginner;

    [StringLength(50)]
    public string Language { get; set; } = "Tiếng Việt";

    [StringLength(2000)]
    public string? Requirements { get; set; }

    [StringLength(2000)]
    public string? LearningObjectives { get; set; }

    public int? InstructorId { get; set; }
}

public class UpdateCourseDto
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ShortDescription { get; set; }

    [Required, StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ThumbnailUrl { get; set; }

    [StringLength(500)]
    public string? PreviewVideoUrl { get; set; }

    public int? CategoryId { get; set; }

    [Range(0, 100000000)]
    public decimal Price { get; set; }

    [Range(0, 100000000)]
    public decimal? DiscountPrice { get; set; }

    public CourseLevel Level { get; set; } = CourseLevel.Beginner;

    [StringLength(50)]
    public string Language { get; set; } = "Tiếng Việt";

    [StringLength(2000)]
    public string? Requirements { get; set; }

    [StringLength(2000)]
    public string? LearningObjectives { get; set; }

    public bool? IsPublished { get; set; }
}
