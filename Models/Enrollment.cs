namespace CourseManagement.Models;

public class Enrollment
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int? OrderId { get; set; }
    public Order? Order { get; set; }
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public decimal ProgressPercent { get; set; }
    public int? LastAccessedLessonId { get; set; }
    public DateTime? LastAccessedAt { get; set; }
}
