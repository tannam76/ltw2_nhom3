using System.ComponentModel.DataAnnotations;
using System.Text;
using ClosedXML.Excel;
using CourseManagement.Data;
using CourseManagement.Extensions;
using CourseManagement.Models;
using CourseManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController(
    AppDbContext db,
    IMemoryCache cache,
    INotificationService notifications,
    IAuditService auditService) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var totalUsers = await db.Users.CountAsync(cancellationToken);
        var totalStudents = await db.Users.CountAsync(u => u.Role == "Student", cancellationToken);
        var totalInstructors = await db.Users.CountAsync(u => u.Role == "Instructor", cancellationToken);
        var totalCourses = await db.Courses.CountAsync(cancellationToken);
        var pendingCourses = await db.Courses.CountAsync(c => c.Status == CourseStatus.PendingReview, cancellationToken);
        var totalOrders = await db.Orders.CountAsync(cancellationToken);
        var totalRevenue = await db.Payments
            .Where(p => p.Status == PaymentStatus.Succeeded)
            .SumAsync(p => p.Amount, cancellationToken);

        var sixMonthsAgo = DateTime.UtcNow.AddMonths(-5);
        var monthStart = new DateTime(sixMonthsAgo.Year, sixMonthsAgo.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var paidPayments = await db.Payments
            .AsNoTracking()
            .Where(p => p.Status == PaymentStatus.Succeeded && (p.PaidAt ?? p.CreatedAt) >= monthStart)
            .ToListAsync(cancellationToken);

        var usersRecent = await db.Users
            .AsNoTracking()
            .Where(u => u.CreatedAt >= monthStart)
            .ToListAsync(cancellationToken);

        var revenueChart = Enumerable.Range(0, 6).Select(offset =>
        {
            var m = monthStart.AddMonths(offset);
            var mNext = m.AddMonths(1);
            var monthPayments = paidPayments.Where(p => (p.PaidAt ?? p.CreatedAt) >= m && (p.PaidAt ?? p.CreatedAt) < mNext);
            return new
            {
                month = $"{m.Month:D2}/{m.Year}",
                revenue = monthPayments.Sum(p => p.Amount),
                transactions = monthPayments.Count()
            };
        }).ToList();

        var userGrowthChart = Enumerable.Range(0, 6).Select(offset =>
        {
            var m = monthStart.AddMonths(offset);
            var mNext = m.AddMonths(1);
            return new
            {
                month = $"{m.Month:D2}/{m.Year}",
                students = usersRecent.Count(u => u.Role == "Student" && u.CreatedAt >= m && u.CreatedAt < mNext),
                instructors = usersRecent.Count(u => u.Role == "Instructor" && u.CreatedAt >= m && u.CreatedAt < mNext)
            };
        }).ToList();

        var recentTransactions = await db.Payments
            .AsNoTracking()
            .Include(p => p.Order)
            .Include(p => p.User)
            .OrderByDescending(p => p.CreatedAt)
            .Take(8)
            .Select(p => new
            {
                p.Id,
                p.TransactionCode,
                OrderCode = p.Order.OrderCode,
                CustomerName = p.User.FullName,
                CustomerEmail = p.User.Email,
                p.Provider,
                p.Amount,
                Status = p.Status.ToString(),
                p.CreatedAt,
                p.PaidAt
            })
            .ToListAsync(cancellationToken);

        var topSellingCourses = await db.Courses
            .AsNoTracking()
            .Include(c => c.Instructor)
            .Where(c => c.Status == CourseStatus.Published)
            .OrderByDescending(c => c.EnrollmentCount)
            .Take(6)
            .Select(c => new
            {
                c.Id,
                c.Title,
                InstructorName = c.Instructor.FullName,
                c.EnrollmentCount,
                c.AverageRating,
                EffectivePrice = c.DiscountPrice ?? c.Price,
                EstimatedRevenue = db.OrderItems
                    .Where(oi => oi.CourseId == c.Id && oi.Order.Status == OrderStatus.Paid)
                    .Sum(oi => oi.FinalPrice)
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            totalUsers,
            totalStudents,
            totalInstructors,
            totalCourses,
            pendingCourses,
            totalOrders,
            totalRevenue,
            revenueChart,
            userGrowthChart,
            recentTransactions,
            topSellingCourses
        });
    }

    [HttpGet("courses")]
    public async Task<IActionResult> GetAllCourses(
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = db.Courses
            .AsNoTracking()
            .Include(c => c.Instructor)
            .Include(c => c.Category)
            .Include(c => c.Lessons)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<CourseStatus>(status, true, out var parsedStatus))
            query = query.Where(c => c.Status == parsedStatus);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c => c.Title.ToLower().Contains(term) || c.Instructor.FullName.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(c => c.Status == CourseStatus.PendingReview)
            .ThenByDescending(c => c.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(c => CoursesController.ToDto(c))
            .ToListAsync(cancellationToken);

        return Ok(new { items, totalCount, pageNumber, pageSize });
    }

    [HttpPatch("courses/{id:int}/status")]
    public async Task<IActionResult> UpdateCourseStatus(
        int id,
        [FromBody] UpdateCourseStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<CourseStatus>(request.Status, true, out var status) || !Enum.IsDefined(status))
            return BadRequest(new { message = "Trạng thái khóa học không hợp lệ." });

        var course = await db.Courses.FindAsync([id], cancellationToken);
        if (course is null) return NotFound(new { message = "Không tìm thấy khóa học." });

        var previousStatus = course.Status;
        var now = DateTime.UtcNow;
        course.Status = status;
        course.IsPublished = status == CourseStatus.Published;
        course.RejectionReason = status == CourseStatus.Rejected
            ? string.IsNullOrWhiteSpace(request.Reason)
                ? "Nội dung chưa đáp ứng tiêu chuẩn xuất bản."
                : request.Reason.Trim()
            : null;
        if (status == CourseStatus.Published)
            course.PublishedAt ??= now;
        course.UpdatedAt = now;

        await db.SaveChangesAsync(cancellationToken);
        cache.Remove("courses_home_summary");

        var (title, type, message) = status switch
        {
            CourseStatus.Published => ("Khóa học đã được xuất bản", "Success", $"Khóa học '{course.Title}' đã được quản trị viên xuất bản."),
            CourseStatus.Rejected => ("Khóa học bị từ chối", "Warning", $"Khóa học '{course.Title}' bị từ chối: {course.RejectionReason}"),
            CourseStatus.PendingReview => ("Khóa học đang chờ duyệt", "Course", $"Khóa học '{course.Title}' đã được chuyển sang trạng thái chờ duyệt."),
            CourseStatus.Archived => ("Khóa học đã lưu trữ", "Course", $"Khóa học '{course.Title}' đã được lưu trữ."),
            _ => ("Khóa học chuyển thành bản nháp", "Course", $"Khóa học '{course.Title}' đã được chuyển về bản nháp.")
        };
        await notifications.NotifyAsync(course.InstructorId, title, message, type, "/instructor/courses", cancellationToken);
        await auditService.LogAsync("ChangeCourseStatus", "Course", id.ToString(),
            $"Đổi trạng thái khóa học '{course.Title}' từ {previousStatus} sang {status}",
            User.GetUserId(), User.GetUserEmail(), HttpContext, cancellationToken);

        return Ok(new { message = "Đã cập nhật trạng thái khóa học.", status = status.ToString(), course.IsPublished });
    }

    [HttpPatch("courses/{id:int}/approve")]
    public async Task<IActionResult> ApproveCourse(int id, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([id], cancellationToken);
        if (course is null) return NotFound();

        course.Status = CourseStatus.Published;
        course.IsPublished = true;
        course.RejectionReason = null;
        course.PublishedAt ??= DateTime.UtcNow;
        course.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        cache.Remove("courses_home_summary");
        await notifications.NotifyAsync(course.InstructorId, "Khóa học đã được duyệt",
            $"Khóa học '{course.Title}' của bạn đã được phê duyệt và xuất bản.", "Success", "/instructor/courses", cancellationToken);
        await auditService.LogAsync("ApproveCourse", "Course", id.ToString(),
            $"Duyệt xuất bản khóa học '{course.Title}'", User.GetUserId(), User.GetUserEmail(), HttpContext, cancellationToken);

        return Ok(new { message = "Đã duyệt xuất bản khóa học.", status = course.Status.ToString() });
    }

    [HttpPatch("courses/{id:int}/reject")]
    public async Task<IActionResult> RejectCourse(int id, [FromBody] RejectCourseRequest request, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([id], cancellationToken);
        if (course is null) return NotFound();

        course.Status = CourseStatus.Rejected;
        course.IsPublished = false;
        course.RejectionReason = string.IsNullOrWhiteSpace(request.Reason)
            ? "Nội dung chưa đáp ứng tiêu chuẩn xuất bản."
            : request.Reason.Trim();
        course.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        cache.Remove("courses_home_summary");
        await notifications.NotifyAsync(course.InstructorId, "Khóa học bị từ chối duyệt",
            $"Khóa học '{course.Title}' bị từ chối: {course.RejectionReason}", "Warning", "/instructor/courses", cancellationToken);
        await auditService.LogAsync("RejectCourse", "Course", id.ToString(),
            $"Từ chối khóa học '{course.Title}': {course.RejectionReason}", User.GetUserId(), User.GetUserEmail(), HttpContext, cancellationToken);

        return Ok(new { message = "Đã từ chối khóa học.", status = course.Status.ToString() });
    }

    [HttpPatch("courses/{id:int}/featured")]
    public async Task<IActionResult> ToggleFeatured(int id, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([id], cancellationToken);
        if (course is null) return NotFound();

        course.IsFeatured = !course.IsFeatured;
        await db.SaveChangesAsync(cancellationToken);
        cache.Remove("courses_home_summary");

        return Ok(new { course.Id, course.IsFeatured });
    }

    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        var roles = await db.Roles
            .AsNoTracking()
            .Select(r => new
            {
                r.Id,
                r.Name,
                r.Description,
                UserCount = r.UserRoles.Count
            })
            .ToListAsync(cancellationToken);
        return Ok(roles);
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders(
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = db.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .Include(o => o.Payments)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OrderStatus>(status, true, out var st))
            query = query.Where(o => o.Status == st);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(o => o.OrderCode.ToLower().Contains(term) || o.User.Email.ToLower().Contains(term) || o.User.FullName.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items = orders.Select(SandboxPaymentService.MapOrder),
            totalCount,
            pageNumber,
            pageSize
        });
    }

    [HttpGet("payments")]
    public async Task<IActionResult> GetPayments(
        [FromQuery] string? status = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = db.Payments
            .AsNoTracking()
            .Include(p => p.Order)
            .Include(p => p.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<PaymentStatus>(status, true, out var st))
            query = query.Where(p => p.Status == st);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.Id,
                p.OrderId,
                OrderCode = p.Order.OrderCode,
                CustomerName = p.User.FullName,
                CustomerEmail = p.User.Email,
                p.TransactionCode,
                p.Provider,
                p.Amount,
                p.Currency,
                Status = p.Status.ToString(),
                p.PaidAt,
                p.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(new { items, totalCount, pageNumber, pageSize });
    }

    [HttpGet("reviews")]
    public async Task<IActionResult> GetAllReviews(CancellationToken cancellationToken)
    {
        var reviews = await db.Reviews
            .AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.Course)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.Id,
                r.CourseId,
                CourseTitle = r.Course.Title,
                UserName = r.User.FullName,
                UserEmail = r.User.Email,
                r.Rating,
                r.Comment,
                r.IsVisible,
                r.CreatedAt
            })
            .ToListAsync(cancellationToken);
        return Ok(reviews);
    }

    [HttpPatch("reviews/{id:int}/visibility")]
    public async Task<IActionResult> ToggleReviewVisibility(int id, CancellationToken cancellationToken)
    {
        var review = await db.Reviews.FindAsync([id], cancellationToken);
        if (review is null) return NotFound();

        review.IsVisible = !review.IsVisible;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { review.Id, review.IsVisible });
    }

    [HttpGet("certificates")]
    public async Task<IActionResult> GetAllCertificates(CancellationToken cancellationToken)
    {
        var certs = await db.Certificates
            .AsNoTracking()
            .OrderByDescending(c => c.IssuedAt)
            .ToListAsync(cancellationToken);
        return Ok(certs);
    }

    [HttpPatch("certificates/{id:int}/revoke")]
    public async Task<IActionResult> ToggleRevokeCertificate(int id, [FromBody] RevokeCertificateRequest? request, CancellationToken cancellationToken)
    {
        var cert = await db.Certificates.FindAsync([id], cancellationToken);
        if (cert is null) return NotFound();

        cert.IsRevoked = !cert.IsRevoked;
        cert.RevokedReason = cert.IsRevoked ? (request?.Reason?.Trim() ?? "Thu hồi bởi quản trị viên.") : null;
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(cert.IsRevoked ? "RevokeCertificate" : "RestoreCertificate",
            "Certificate", id.ToString(), $"Chứng chỉ {cert.CertificateCode}",
            User.GetUserId(), User.GetUserEmail(), HttpContext, cancellationToken);

        return Ok(cert);
    }

    [HttpPost("notifications/broadcast")]
    public async Task<IActionResult> BroadcastNotification([FromBody] BroadcastNotificationRequest request, CancellationToken cancellationToken)
    {
        var query = db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(request.TargetRole))
            query = query.Where(u => u.Role == request.TargetRole.Trim());

        var userIds = await query.Select(u => u.Id).ToListAsync(cancellationToken);
        await notifications.NotifyManyAsync(userIds, request.Title.Trim(), request.Message.Trim(),
            request.Type ?? "Info", request.LinkUrl, cancellationToken);

        await auditService.LogAsync("BroadcastNotification", "Notification", null,
            $"Gửi thông báo tới {userIds.Count} người dùng (Role={request.TargetRole ?? "All"})",
            User.GetUserId(), User.GetUserEmail(), HttpContext, cancellationToken);

        return Ok(new { sentCount = userIds.Count });
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken)
    {
        var settings = await db.SystemSettings.AsNoTracking().OrderBy(s => s.Group).ThenBy(s => s.Key).ToListAsync(cancellationToken);
        return Ok(settings);
    }

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings([FromBody] List<UpdateSettingItem> items, CancellationToken cancellationToken)
    {
        var email = User.GetUserEmail();
        foreach (var item in items)
        {
            var setting = await db.SystemSettings.FirstOrDefaultAsync(s => s.Key == item.Key, cancellationToken);
            if (setting is not null)
            {
                setting.Value = item.Value;
                setting.UpdatedAt = DateTime.UtcNow;
                setting.UpdatedBy = email;
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync("UpdateSystemSettings", "SystemSetting", null,
            $"Cập nhật {items.Count} cấu hình hệ thống", User.GetUserId(), email, HttpContext, cancellationToken);

        return Ok(new { message = "Đã lưu cấu hình hệ thống." });
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] string? search = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(a =>
                a.Action.ToLower().Contains(term) ||
                a.EntityName.ToLower().Contains(term) ||
                (a.UserEmail != null && a.UserEmail.ToLower().Contains(term)) ||
                (a.Details != null && a.Details.ToLower().Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new { items, totalCount, pageNumber, pageSize });
    }

    [HttpGet("reports/export")]
    public async Task<IActionResult> ExportReport(
        [FromQuery] string type = "orders",
        [FromQuery] string format = "csv",
        CancellationToken cancellationToken = default)
    {
        var headers = new List<string>();
        var rows = new List<List<string>>();

        switch (type.Trim().ToLowerInvariant())
        {
            case "users":
                headers.AddRange(["ID", "Họ tên", "Email", "Vai trò", "Trạng thái", "Ngày tạo (UTC)"]);
                var users = await db.Users.AsNoTracking().OrderBy(u => u.Id).ToListAsync(cancellationToken);
                rows.AddRange(users.Select(u => new List<string>
                {
                    u.Id.ToString(), u.FullName, u.Email, u.Role,
                    u.IsLocked ? "Đã khóa" : "Hoạt động", u.CreatedAt.ToString("yyyy-MM-dd HH:mm")
                }));
                break;

            case "courses":
                headers.AddRange(["ID", "Tên khóa học", "Giảng viên", "Danh mục", "Giá (VND)", "Trạng thái", "Học viên", "Đánh giá"]);
                var courses = await db.Courses.AsNoTracking().Include(c => c.Instructor).Include(c => c.Category).OrderBy(c => c.Id).ToListAsync(cancellationToken);
                rows.AddRange(courses.Select(c => new List<string>
                {
                    c.Id.ToString(), c.Title, c.Instructor.FullName, c.Category?.Name ?? "",
                    (c.DiscountPrice ?? c.Price).ToString("0"), c.Status.ToString(),
                    c.EnrollmentCount.ToString(), c.AverageRating.ToString("0.00")
                }));
                break;

            default:
                headers.AddRange(["Mã đơn", "Khách hàng", "Email", "Tạm tính", "Giảm giá", "Thành tiền", "Trạng thái", "Ngày tạo (UTC)"]);
                var orders = await db.Orders.AsNoTracking().Include(o => o.User).OrderByDescending(o => o.CreatedAt).ToListAsync(cancellationToken);
                rows.AddRange(orders.Select(o => new List<string>
                {
                    o.OrderCode, o.User.FullName, o.User.Email,
                    o.SubtotalAmount.ToString("0"), o.DiscountAmount.ToString("0"), o.TotalAmount.ToString("0"),
                    o.Status.ToString(), o.CreatedAt.ToString("yyyy-MM-dd HH:mm")
                }));
                break;
        }

        if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Report");
            for (int c = 0; c < headers.Count; c++)
            {
                sheet.Cell(1, c + 1).Value = headers[c];
                sheet.Cell(1, c + 1).Style.Font.Bold = true;
            }
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Count; c++)
                {
                    sheet.Cell(r + 2, c + 1).Value = rows[r][c];
                }
            }
            sheet.Columns().AdjustToContents();
            using var ms = new MemoryStream();
            workbook.SaveAs(ms);
            return File(ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"baocao-{type}-{DateTime.UtcNow:yyyyMMdd}.xlsx");
        }

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", headers.Select(EscapeCsv)));
        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",", row.Select(EscapeCsv)));
        }
        var bom = Encoding.UTF8.GetPreamble();
        var csvBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var combined = bom.Concat(csvBytes).ToArray();
        return File(combined, "text/csv; charset=utf-8", $"baocao-{type}-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private static string EscapeCsv(string? val)
    {
        val ??= string.Empty;
        if (val.Contains(',') || val.Contains('"') || val.Contains('\n'))
            return $"\"{val.Replace("\"", "\"\"")}\"";
        return val;
    }
}

public record RejectCourseRequest(string? Reason);

public class UpdateCourseStatusRequest
{
    [Required]
    public string Status { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Reason { get; set; }
}
public record RevokeCertificateRequest(string? Reason);
public class BroadcastNotificationRequest
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;
    [Required, StringLength(1000)]
    public string Message { get; set; } = string.Empty;
    public string? Type { get; set; } = "Info";
    public string? TargetRole { get; set; }
    public string? LinkUrl { get; set; }
}
public record UpdateSettingItem(string Key, string Value);
