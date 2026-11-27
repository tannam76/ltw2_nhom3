using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CourseManagement.Data;
using CourseManagement.DTOs.Commerce;
using CourseManagement.Exceptions;
using CourseManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Services;

/// <summary>
/// Sandbox payment gateway implementing IPaymentService with HMAC-SHA256 webhook verification
/// and idempotent serializable enrollment fulfillment.
/// Replace or add PayOS/VNPay implementations via IPaymentService when production merchant credentials are configured.
/// </summary>
public class SandboxPaymentService : IPaymentService
{
    private static readonly string EphemeralDevWebhookKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly IHostEnvironment _env;
    private readonly INotificationService _notifications;
    private readonly IAuditService _audit;

    public SandboxPaymentService(
        AppDbContext db,
        IConfiguration config,
        IHostEnvironment env,
        INotificationService notifications,
        IAuditService audit)
    {
        _db = db;
        _config = config;
        _env = env;
        _notifications = notifications;
        _audit = audit;
    }

    public string ProviderName => _config["Payment:Provider"] ?? "Sandbox";
    public bool IsSandboxMode => !string.Equals(ProviderName, "Production", StringComparison.OrdinalIgnoreCase);

    public async Task<PaymentIntentResultDto> CreatePaymentIntentAsync(
        Order order,
        string? returnUrl,
        CancellationToken cancellationToken = default)
    {
        if (order.Status == OrderStatus.Paid)
            throw new ConflictException("Đơn hàng này đã được thanh toán trước đó.");

        if (order.Status == OrderStatus.Cancelled)
            throw new BadRequestException("Đơn hàng đã bị hủy.");

        var txCode = $"TXN-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var callbackBase = returnUrl ?? _config["Payment:CallbackBaseUrl"] ?? "http://localhost:5173/payment/result";
        var separator = callbackBase.Contains('?') ? "&" : "?";
        var paymentUrl = $"{callbackBase}{separator}orderCode={Uri.EscapeDataString(order.OrderCode)}&tx={Uri.EscapeDataString(txCode)}&mode=sandbox";
        var signature = ComputeWebhookSignature(order.OrderCode, txCode, order.TotalAmount, "Succeeded");

        var payment = new Payment
        {
            OrderId = order.Id,
            UserId = order.UserId,
            TransactionCode = txCode,
            Provider = "Sandbox",
            Amount = order.TotalAmount,
            Currency = "VND",
            Status = PaymentStatus.Pending,
            PaymentUrl = paymentUrl,
            Signature = signature,
            CreatedAt = DateTime.UtcNow
        };

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(cancellationToken);

        return new PaymentIntentResultDto
        {
            PaymentId = payment.Id,
            OrderId = order.Id,
            OrderCode = order.OrderCode,
            TransactionCode = txCode,
            Provider = "Sandbox",
            IsSandboxMode = true,
            ModeNotice = "Chế độ thanh toán thử nghiệm (Sandbox Mode) — không phát sinh giao dịch tiền thật.",
            Amount = order.TotalAmount,
            PaymentUrl = paymentUrl,
            Signature = signature
        };
    }

    public string ComputeWebhookSignature(string orderCode, string transactionCode, decimal amount, string status)
    {
        var secret = ResolveWebhookSecret();
        var canonical = $"{orderCode}|{transactionCode}|{amount.ToString("0.00", CultureInfo.InvariantCulture)}|{status}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public bool VerifyWebhookSignature(PaymentWebhookDto webhook)
    {
        if (string.IsNullOrWhiteSpace(webhook.Signature))
            return false;

        var expected = ComputeWebhookSignature(webhook.OrderCode, webhook.TransactionCode, webhook.Amount, webhook.Status);
        var provided = webhook.Signature.Trim().ToLowerInvariant();
        if (expected.Length != provided.Length)
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(provided));
    }

    public async Task<OrderDto> ProcessWebhookAsync(
        PaymentWebhookDto webhook,
        string? rawPayload = null,
        CancellationToken cancellationToken = default)
    {
        if (!VerifyWebhookSignature(webhook))
            throw new UnauthorizedException("Chữ ký webhook thanh toán không hợp lệ.");

        var idempotencyKey = string.IsNullOrWhiteSpace(webhook.IdempotencyKey)
            ? $"{webhook.OrderCode}:{webhook.TransactionCode}:{webhook.Status}"
            : webhook.IdempotencyKey.Trim();

        // Use explicit Serializable transaction when relational DB supports it (handles race conditions)
        var useTransaction = _db.Database.IsRelational();
        await using var tx = useTransaction
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        // Idempotency check 1: Has this exact idempotency key already been processed?
        var alreadyProcessedByKey = await _db.Payments
            .AnyAsync(p => p.IdempotencyKey == idempotencyKey && p.Status != PaymentStatus.Pending, cancellationToken);

        var order = await _db.Orders
            .Include(o => o.User)
            .Include(o => o.Items)
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.OrderCode == webhook.OrderCode, cancellationToken);

        if (order is null)
            throw new NotFoundException($"Không tìm thấy đơn hàng {webhook.OrderCode}.");

        if (alreadyProcessedByKey || order.Status == OrderStatus.Paid)
        {
            if (tx is not null) await tx.CommitAsync(cancellationToken);
            return MapOrder(order);
        }

        // Validate amount strictly matches server-computed order total
        if (decimal.Round(webhook.Amount, 2) != decimal.Round(order.TotalAmount, 2))
            throw new BadRequestException("Số tiền thanh toán không khớp với giá trị đơn hàng.");

        var payment = order.Payments.FirstOrDefault(p => p.TransactionCode == webhook.TransactionCode);
        if (payment is null)
        {
            payment = new Payment
            {
                OrderId = order.Id,
                UserId = order.UserId,
                TransactionCode = webhook.TransactionCode,
                Provider = webhook.Provider ?? "Sandbox",
                Amount = order.TotalAmount,
                Currency = "VND",
                CreatedAt = DateTime.UtcNow
            };
            _db.Payments.Add(payment);
        }

        payment.Signature = webhook.Signature;
        payment.RawWebhookPayload = rawPayload;
        payment.IdempotencyKey = idempotencyKey;

        var isSuccess = string.Equals(webhook.Status, "Succeeded", StringComparison.OrdinalIgnoreCase);
        var now = DateTime.UtcNow;

        if (isSuccess)
        {
            payment.Status = PaymentStatus.Succeeded;
            payment.PaidAt = now;
            order.Status = OrderStatus.Paid;
            order.PaidAt = now;

            if (order.CouponId.HasValue)
            {
                var coupon = await _db.Coupons.FindAsync([order.CouponId.Value], cancellationToken);
                if (coupon is not null)
                    coupon.UsedCount++;
            }

            // Grant enrollments idempotently (prevent duplicate enrollment)
            var existingCourseIds = await _db.Enrollments
                .Where(e => e.UserId == order.UserId)
                .Select(e => e.CourseId)
                .ToListAsync(cancellationToken);

            foreach (var item in order.Items)
            {
                if (!existingCourseIds.Contains(item.CourseId))
                {
                    _db.Enrollments.Add(new Enrollment
                    {
                        UserId = order.UserId,
                        CourseId = item.CourseId,
                        OrderId = order.Id,
                        EnrolledAt = now,
                        ProgressPercent = 0
                    });

                    var course = await _db.Courses.FindAsync([item.CourseId], cancellationToken);
                    if (course is not null)
                        course.EnrollmentCount++;
                }
            }

            // Clear purchased courses from user's cart
            var cart = await _db.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.UserId == order.UserId, cancellationToken);
            if (cart is not null)
            {
                var purchasedIds = order.Items.Select(i => i.CourseId).ToHashSet();
                var toRemove = cart.Items.Where(ci => purchasedIds.Contains(ci.CourseId)).ToList();
                _db.CartItems.RemoveRange(toRemove);
                cart.CouponCode = null;
                cart.UpdatedAt = now;
            }

            await _db.SaveChangesAsync(cancellationToken);

            if (tx is not null) await tx.CommitAsync(cancellationToken);

            await _notifications.NotifyAsync(
                order.UserId,
                "Thanh toán thành công",
                $"Đơn hàng {order.OrderCode} ({order.TotalAmount:N0}đ) đã thanh toán thành công. Bạn có thể vào học ngay!",
                "Order",
                "/student/courses",
                cancellationToken);

            await _audit.LogAsync(
                "PaymentSucceeded",
                "Order",
                order.Id.ToString(),
                $"Xác nhận thanh toán {order.OrderCode} qua {payment.Provider}, TXN={payment.TransactionCode}",
                order.UserId,
                order.User?.Email,
                cancellationToken: cancellationToken);
        }
        else
        {
            payment.Status = PaymentStatus.Failed;
            order.Status = OrderStatus.Failed;
            await _db.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);

            await _notifications.NotifyAsync(
                order.UserId,
                "Thanh toán chưa hoàn tất",
                $"Giao dịch cho đơn hàng {order.OrderCode} không thành công. Bạn có thể thử thanh toán lại.",
                "Warning",
                "/student/orders",
                cancellationToken);
        }

        return MapOrder(order);
    }

    private string ResolveWebhookSecret()
    {
        var secret = _config["Payment:WebhookSecret"];
        if (!string.IsNullOrWhiteSpace(secret))
            return secret;

        if (_env.IsDevelopment())
            return EphemeralDevWebhookKey;

        throw new InvalidOperationException("Payment:WebhookSecret is not configured.");
    }

    public static OrderDto MapOrder(Order order) => new()
    {
        Id = order.Id,
        OrderCode = order.OrderCode,
        UserId = order.UserId,
        UserName = order.User?.FullName ?? string.Empty,
        UserEmail = order.User?.Email ?? string.Empty,
        CouponCode = order.CouponCode,
        SubtotalAmount = order.SubtotalAmount,
        DiscountAmount = order.DiscountAmount,
        TotalAmount = order.TotalAmount,
        Status = order.Status.ToString(),
        CreatedAt = order.CreatedAt,
        PaidAt = order.PaidAt,
        Items = order.Items.Select(i => new OrderItemDto
        {
            Id = i.Id,
            CourseId = i.CourseId,
            CourseTitle = i.CourseTitle,
            UnitPrice = i.UnitPrice,
            DiscountAmount = i.DiscountAmount,
            FinalPrice = i.FinalPrice
        }).ToList(),
        Payments = order.Payments.OrderByDescending(p => p.CreatedAt).Select(p => new PaymentDto
        {
            Id = p.Id,
            OrderId = p.OrderId,
            OrderCode = order.OrderCode,
            TransactionCode = p.TransactionCode,
            Provider = p.Provider,
            Amount = p.Amount,
            Currency = p.Currency,
            Status = p.Status.ToString(),
            PaymentUrl = p.PaymentUrl,
            PaidAt = p.PaidAt,
            CreatedAt = p.CreatedAt
        }).ToList()
    };
}
