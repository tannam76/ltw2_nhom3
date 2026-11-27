using System.ComponentModel.DataAnnotations;

namespace CourseManagement.DTOs.Quiz;

public class UpdateQuizDto
{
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
