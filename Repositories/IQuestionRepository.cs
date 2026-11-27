using CourseManagement.Models;

namespace CourseManagement.Repositories;

public interface IQuestionRepository
{
    Task<Question> AddAsync(Question question, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Question>> GetRecentAsync(int count = 10, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Question>> GetByLessonAsync(int lessonId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Question>> GetByCourseAsync(int courseId, CancellationToken cancellationToken = default);
}
