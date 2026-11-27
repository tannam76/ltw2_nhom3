namespace CourseManagement.Models;

public enum CourseStatus
{
    Draft = 0,
    PendingReview = 1,
    Published = 2,
    Rejected = 3,
    Archived = 4
}

public enum CourseLevel
{
    AllLevels = 0,
    Beginner = 1,
    Intermediate = 2,
    Advanced = 3
}

public class Course
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string? PreviewVideoUrl { get; set; }

    public int InstructorId { get; set; }
    public User Instructor { get; set; } = null!;

    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    public decimal Price { get; set; }
    public decimal? DiscountPrice { get; set; }
    public CourseLevel Level { get; set; } = CourseLevel.Beginner;
    public string Language { get; set; } = "Tiếng Việt";
    public string? Requirements { get; set; }
    public string? LearningObjectives { get; set; }

    public CourseStatus Status { get; set; } = CourseStatus.Draft;
    public string? RejectionReason { get; set; }
    public bool IsPublished { get; set; }
    public bool IsFeatured { get; set; }

    public int TotalDurationMinutes { get; set; }
    public decimal AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public int EnrollmentCount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }

    public ICollection<CourseSection> Sections { get; set; } = new List<CourseSection>();
    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
    public ICollection<Quiz> Quizzes { get; set; } = new List<Quiz>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Wishlist> Wishlists { get; set; } = new List<Wishlist>();
}

public class CourseSection
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Order { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
}
