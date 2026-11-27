using CourseManagement.Data;
using CourseManagement.Models;

namespace CourseManagement.Services;

public interface IAuditService
{
    Task LogAsync(
        string action,
        string entityName,
        string? entityId = null,
        string? details = null,
        int? userId = null,
        string? userEmail = null,
        HttpContext? httpContext = null,
        CancellationToken cancellationToken = default);
}

public class AuditService(AppDbContext db) : IAuditService
{
    public async Task LogAsync(
        string action,
        string entityName,
        string? entityId = null,
        string? details = null,
        int? userId = null,
        string? userEmail = null,
        HttpContext? httpContext = null,
        CancellationToken cancellationToken = default)
    {
        var ipAddress = httpContext?.Connection.RemoteIpAddress?.ToString();
        var userAgent = httpContext?.Request.Headers.UserAgent.ToString();
        if (userAgent?.Length > 500)
            userAgent = userAgent[..500];

        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            UserEmail = userEmail,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Details = details?.Length > 4000 ? details[..4000] : details,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}
