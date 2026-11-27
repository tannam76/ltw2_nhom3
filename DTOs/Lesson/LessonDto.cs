using System.ComponentModel.DataAnnotations;

namespace CourseManagement.DTOs.Lesson;

public class LessonDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public int? SectionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Content { get; set; }
    public string? VideoUrl { get; set; }
    public int DurationSeconds { get; set; }
    public int Order { get; set; }
    public bool IsFreePreview { get; set; }
    public bool IsPublished { get; set; }
    public int QuestionCount { get; set; }
    public List<LessonResourceDto> Resources { get; set; } = [];
    public List<CourseManagement.DTOs.LessonQuestion.LessonQuestionDto>? Questions { get; set; }
}

public class LessonResourceDto
{
    public int Id { get; set; }
    public int LessonId { get; set; }
    public int? StoredFileId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
}

public class CreateLessonDto
{
    [Required]
    public int CourseId { get; set; }

    public int? SectionId { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    public string? Content { get; set; }

    [StringLength(500)]
    public string? VideoUrl { get; set; }

    [Range(0, 86400)]
    public int DurationSeconds { get; set; } = 300;

    [Range(0, int.MaxValue)]
    public int Order { get; set; }

    public bool IsFreePreview { get; set; }
    public bool IsPublished { get; set; } = true;

    public bool AutoGenerateQuestions { get; set; } = false;

    [Range(1, 10)]
    public int AutoQuestionCount { get; set; } = 3;

    public string AutoQuestionType { get; set; } = "Both";

    public int? CreatorId { get; set; }
}

public class UpdateLessonDto
{
    public int? SectionId { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    public string? Content { get; set; }

    [StringLength(500)]
    public string? VideoUrl { get; set; }

    [Range(0, 86400)]
    public int DurationSeconds { get; set; }

    [Range(0, int.MaxValue)]
    public int Order { get; set; }

    public bool IsFreePreview { get; set; }
    public bool IsPublished { get; set; } = true;
}

public class CreateLessonResourceDto
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string FileUrl { get; set; } = string.Empty;

    [StringLength(50)]
    public string FileType { get; set; } = "pdf";

    public long FileSizeBytes { get; set; }
    public int? StoredFileId { get; set; }
}
