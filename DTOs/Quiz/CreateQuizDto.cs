using System.ComponentModel.DataAnnotations;

namespace CourseManagement.DTOs.Quiz;

public class CreateQuizDto
{
    [Required]
    public int CourseId { get; set; }

    public int? LessonId { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(0, 100)]
    public int PassingScore { get; set; } = 60;

    [Range(1, 300)]
    public int? TimeLimitMinutes { get; set; }

    [Range(1, 100)]
    public int? MaxAttempts { get; set; }

    public bool IsPublished { get; set; } = true;

    [MinLength(1)]
    public List<CreateQuizQuestionDto> Questions { get; set; } = [];
}

public class CreateQuizQuestionDto
{
    [Required, StringLength(2000)]
    public string Question { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Explanation { get; set; }

    [Range(1, 100)]
    public int Points { get; set; } = 1;

    public bool AllowMultiple { get; set; }

    [MinLength(2)]
    public List<CreateQuizOptionDto> Options { get; set; } = [];

    // Backward-compatible single correct index if Options[i].IsCorrect isn't explicitly set
    [Range(0, int.MaxValue)]
    public int CorrectOptionIndex { get; set; }
}

public class CreateQuizOptionDto
{
    [Required, StringLength(500)]
    public string Text { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }
}
