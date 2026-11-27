using CourseManagement.Data;
using CourseManagement.Models;

namespace CourseManagement.Services;

public interface INotificationService
{
    Task NotifyAsync(
        int userId,
        string title,
        string message,
        string type = "Info",
        string? linkUrl = null,
        CancellationToken cancellationToken = default);

    Task NotifyManyAsync(
        IEnumerable<int> userIds,
        string title,
        string message,
        string type = "Info",
        string? linkUrl = null,
        CancellationToken cancellationToken = default);
}

public class NotificationService(AppDbContext db) : INotificationService
{
    public async Task NotifyAsync(
        int userId,
        string title,
        string message,
        string type = "Info",
        string? linkUrl = null,
        CancellationToken cancellationToken = default)
    {
        db.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Type = type,
            LinkUrl = linkUrl,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task NotifyManyAsync(
        IEnumerable<int> userIds,
        string title,
        string message,
        string type = "Info",
        string? linkUrl = null,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var items = userIds.Distinct().Select(uid => new Notification
        {
            UserId = uid,
            Title = title,
            Message = message,
            Type = type,
            LinkUrl = linkUrl,
            IsRead = false,
            CreatedAt = now
        }).ToList();

        if (items.Count == 0) return;

        db.Notifications.AddRange(items);
        await db.SaveChangesAsync(cancellationToken);
    }
}
