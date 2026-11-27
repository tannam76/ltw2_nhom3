namespace CourseManagement.DTOs.Quiz;

public class QuizDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public int? LessonId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int PassingScore { get; set; }
    public int? TimeLimitMinutes { get; set; }
    public int? MaxAttempts { get; set; }
    public bool IsPublished { get; set; }
    public int QuestionCount { get; set; }
    public IReadOnlyList<QuizQuestionDto> Questions { get; set; } = [];
}

public class QuizQuestionDto
{
    public int Id { get; set; }
    public string Question { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public int Points { get; set; }
    public bool AllowMultiple { get; set; }
    public int Order { get; set; }
    public IReadOnlyList<QuizOptionDto> Options { get; set; } = [];
}

public class QuizOptionDto
{
    public int Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public int Order { get; set; }
    public bool? IsCorrect { get; set; }
}

public class QuizAttemptDto
{
    public int Id { get; set; }
    public int QuizId { get; set; }
    public string QuizTitle { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public decimal Score { get; set; }
    public int CorrectCount { get; set; }
    public int TotalQuestions { get; set; }
    public bool Passed { get; set; }
    public int PassingScore { get; set; }
    public int TimeSpentSeconds { get; set; }
    public bool IsCompleted { get; set; }
    public IReadOnlyList<QuizQuestionResultDto>? Results { get; set; }
}

public class QuizQuestionResultDto
{
    public int QuestionId { get; set; }
    public bool IsCorrect { get; set; }
    public List<int> SelectedOptionIds { get; set; } = [];
    public List<int> CorrectOptionIds { get; set; } = [];
    public string? Explanation { get; set; }
}

public class SubmitQuizAttemptDto
{
    public int? AttemptId { get; set; }
    // key = questionId, value = list of selected option IDs (preferred) OR single option index
    public Dictionary<int, List<int>>? SelectedOptions { get; set; }
    // Backward-compatible key = questionId, value = chosen option index (0-based)
    public Dictionary<int, int>? Answers { get; set; }
}
