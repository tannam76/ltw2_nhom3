using System.Data;
using CourseManagement.Data;
using CourseManagement.DTOs.Commerce;
using CourseManagement.Extensions;
using CourseManagement.Models;
using CourseManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController(
    AppDbContext db,
    INotificationService notifications,
    IAuditService auditService) : ControllerBase
{
    [HttpGet("my")]
    public async Task<ActionResult<IEnumerable<OrderDto>>> GetMyOrders(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var orders = await db.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .Include(o => o.Payments)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(orders.Select(SandboxPaymentService.MapOrder));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null) return NotFound();
        if (!User.IsAdmin() && order.UserId != User.GetUserId())
            return Forbid();

        return Ok(SandboxPaymentService.MapOrder(order));
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create([FromBody] CreateOrderDto? dto, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var useTransaction = db.Database.IsRelational();
        await using var tx = useTransaction
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var cart = await db.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        var targetCourseIds = dto?.CourseIds is { Count: > 0 }
            ? dto.CourseIds.Distinct().ToList()
            : cart?.Items.Select(i => i.CourseId).Distinct().ToList() ?? [];

        if (targetCourseIds.Count == 0)
            return BadRequest(new { message = "Giỏ hàng trống. Vui lòng chọn ít nhất một khóa học." });

        var courses = await db.Courses
            .Where(c => targetCourseIds.Contains(c.Id) && c.Status == CourseStatus.Published)
            .ToListAsync(cancellationToken);

        if (courses.Count != targetCourseIds.Count)
            return BadRequest(new { message = "Một hoặc nhiều khóa học không tồn tại hoặc chưa xuất bản." });

        var enrolledIds = await db.Enrollments
            .Where(e => e.UserId == userId && targetCourseIds.Contains(e.CourseId))
            .Select(e => e.CourseId)
            .ToListAsync(cancellationToken);

        if (enrolledIds.Count > 0)
            return Conflict(new { message = "Bạn đã đăng ký một hoặc nhiều khóa học trong danh sách này." });

        // Server-side price & coupon calculation
        decimal subtotal = courses.Sum(c => c.DiscountPrice ?? c.Price);
        decimal discount = 0m;
        Coupon? appliedCoupon = null;

        var couponCode = !string.IsNullOrWhiteSpace(dto?.CouponCode)
            ? dto!.CouponCode!.Trim().ToUpperInvariant()
            : cart?.CouponCode;

        if (!string.IsNullOrWhiteSpace(couponCode))
        {
            appliedCoupon = await db.Coupons.FirstOrDefaultAsync(c => c.Code == couponCode, cancellationToken);
            var eval = PricingService.CalculateCouponDiscount(appliedCoupon, courses, subtotal, DateTime.UtcNow);
            if (!eval.IsValid)
                return BadRequest(new { message = eval.Message });
            discount = eval.DiscountAmount;
        }

        decimal total = Math.Max(0m, subtotal - discount);
        var now = DateTime.UtcNow;
        var orderCode = $"ORD-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var order = new Order
        {
            OrderCode = orderCode,
            UserId = userId,
            CouponId = appliedCoupon?.Id,
            CouponCode = appliedCoupon?.Code,
            SubtotalAmount = subtotal,
            DiscountAmount = discount,
            TotalAmount = total,
            Status = total == 0m ? OrderStatus.Paid : OrderStatus.Pending,
            CreatedAt = now,
            PaidAt = total == 0m ? now : null,
            Items = courses.Select(c =>
            {
                var unitPrice = c.DiscountPrice ?? c.Price;
                var itemDiscount = subtotal > 0 && discount > 0
                    ? Math.Round(discount * (unitPrice / subtotal), 0)
                    : 0m;
                return new OrderItem
                {
                    CourseId = c.Id,
                    CourseTitle = c.Title,
                    UnitPrice = unitPrice,
                    DiscountAmount = itemDiscount,
                    FinalPrice = Math.Max(0m, unitPrice - itemDiscount)
                };
            }).ToList()
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        // If total is 0đ (100% discount or free courses), fulfill immediately!
        if (total == 0m)
        {
            if (appliedCoupon is not null)
                appliedCoupon.UsedCount++;

            db.Payments.Add(new Payment
            {
                OrderId = order.Id,
                UserId = userId,
                TransactionCode = $"TXN-FREE-{order.OrderCode}",
                Provider = "Free",
                Amount = 0m,
                Currency = "VND",
                Status = PaymentStatus.Succeeded,
                IdempotencyKey = $"free-{order.OrderCode}",
                PaidAt = now,
                CreatedAt = now
            });

            foreach (var c in courses)
            {
                db.Enrollments.Add(new Enrollment
                {
                    UserId = userId,
                    CourseId = c.Id,
                    OrderId = order.Id,
                    EnrolledAt = now,
                    ProgressPercent = 0m
                });
                c.EnrollmentCount++;
            }

            if (cart is not null)
            {
                var purchasedIds = targetCourseIds.ToHashSet();
                db.CartItems.RemoveRange(cart.Items.Where(i => purchasedIds.Contains(i.CourseId)));
                cart.CouponCode = null;
            }

            await db.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);

            await notifications.NotifyAsync(
                userId,
                "Đăng ký khóa học thành công",
                $"Đơn hàng {order.OrderCode} (0đ) đã hoàn tất. Bạn có thể bắt đầu học ngay!",
                "Order",
                "/student/courses",
                cancellationToken);
        }
        else
        {
            if (tx is not null) await tx.CommitAsync(cancellationToken);
        }

        await auditService.LogAsync("CreateOrder", "Order", order.Id.ToString(),
            $"Tạo đơn hàng {order.OrderCode} tổng {order.TotalAmount:N0}đ", userId, User.GetUserEmail(), HttpContext, cancellationToken);

        var reloaded = await db.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .Include(o => o.Payments)
            .FirstAsync(o => o.Id == order.Id, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, SandboxPaymentService.MapOrder(reloaded));
    }

    [HttpPatch("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        var order = await db.Orders.FindAsync([id], cancellationToken);
        if (order is null) return NotFound();

        if (!User.IsAdmin() && order.UserId != User.GetUserId())
            return Forbid();

        if (order.Status != OrderStatus.Pending)
            return BadRequest(new { message = "Chỉ có thể hủy đơn hàng đang chờ thanh toán." });

        order.Status = OrderStatus.Cancelled;
        order.CancelledAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Đã hủy đơn hàng.", status = order.Status.ToString() });
    }
}
