namespace CourseManagement.Models;

public class Lesson
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public int? SectionId { get; set; }
    public CourseSection? Section { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Content { get; set; }
    public string? VideoUrl { get; set; }
    public int DurationSeconds { get; set; }
    public int Order { get; set; }
    public bool IsFreePreview { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<LessonResource> Resources { get; set; } = new List<LessonResource>();
    public ICollection<Quiz> Quizzes { get; set; } = new List<Quiz>();
    public ICollection<LessonProgress> Progresses { get; set; } = new List<LessonProgress>();
}

public class LessonResource
{
    public int Id { get; set; }
    public int LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;

    public int? StoredFileId { get; set; }
    public StoredFile? StoredFile { get; set; }

    public string Title { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string FileType { get; set; } = "pdf";
    public long FileSizeBytes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
