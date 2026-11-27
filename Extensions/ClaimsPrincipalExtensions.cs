using System.Security.Claims;

namespace CourseManagement.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? user.FindFirst("sub")?.Value;
        return int.TryParse(claim, out var id) ? id : 0;
    }

    public static string GetUserRole(this ClaimsPrincipal user)
        => user.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;

    public static string GetUserEmail(this ClaimsPrincipal user)
        => user.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty;

    public static bool IsAdmin(this ClaimsPrincipal user)
        => string.Equals(user.GetUserRole(), "Admin", StringComparison.OrdinalIgnoreCase);

    public static bool IsInstructorOrAdmin(this ClaimsPrincipal user)
    {
        var role = user.GetUserRole();
        return string.Equals(role, "Instructor", StringComparison.OrdinalIgnoreCase)
            || string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);
    }
}
