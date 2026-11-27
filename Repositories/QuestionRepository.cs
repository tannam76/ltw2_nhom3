using CourseManagement.Data;
using CourseManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Repositories;

public class QuestionRepository(AppDbContext context) : IQuestionRepository
{
    public async Task<Question> AddAsync(Question question, CancellationToken cancellationToken = default)
    {
        var entry = await context.Questions.AddAsync(question, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return entry.Entity;
    }

    public async Task<IReadOnlyList<Question>> GetRecentAsync(int count = 10, CancellationToken cancellationToken = default)
    {
        return await context.Questions
            .AsNoTracking()
            .Include(q => q.Options.OrderBy(o => o.Order))
            .OrderByDescending(q => q.CreatedAt)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Question>> GetByLessonAsync(int lessonId, CancellationToken cancellationToken = default)
    {
        return await context.Questions
            .AsNoTracking()
            .Include(q => q.Options.OrderBy(o => o.Order))
            .Where(q => q.LessonId == lessonId)
            .OrderBy(q => q.Order)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Question>> GetByCourseAsync(int courseId, CancellationToken cancellationToken = default)
    {
        return await context.Questions
            .AsNoTracking()
            .Include(q => q.Options.OrderBy(o => o.Order))
            .Where(q => q.CourseId == courseId)
            .OrderBy(q => q.Order)
            .ToListAsync(cancellationToken);
    }
}
