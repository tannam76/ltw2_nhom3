using System.ComponentModel.DataAnnotations;
using CourseManagement.Models;

namespace CourseManagement.DTOs.Commerce;

public class CartDto
{
    public int Id { get; set; }
    public string? CouponCode { get; set; }
    public string? CouponMessage { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public List<CartItemDto> Items { get; set; } = [];
}

public class CartItemDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string InstructorName { get; set; } = string.Empty;
    public decimal OriginalPrice { get; set; }
    public decimal EffectivePrice { get; set; }
    public DateTime AddedAt { get; set; }
}

public class AddToCartDto
{
    [Required]
    public int CourseId { get; set; }
}

public class ApplyCouponDto
{
    [Required, StringLength(50)]
    public string Code { get; set; } = string.Empty;
}

public class CreateOrderDto
{
    public List<int>? CourseIds { get; set; }
    [StringLength(50)]
    public string? CouponCode { get; set; }
}

public class OrderDto
{
    public int Id { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string? CouponCode { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public List<OrderItemDto> Items { get; set; } = [];
    public List<PaymentDto> Payments { get; set; } = [];
}

public class OrderItemDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalPrice { get; set; }
}

public class PaymentDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string TransactionCode { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public string Status { get; set; } = string.Empty;
    public string? PaymentUrl { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreatePaymentRequestDto
{
    [Required]
    public int OrderId { get; set; }
    public string Provider { get; set; } = "Sandbox";
    public string? ReturnUrl { get; set; }
}

public class PaymentIntentResultDto
{
    public int PaymentId { get; set; }
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string TransactionCode { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public bool IsSandboxMode { get; set; }
    public string ModeNotice { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentUrl { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
}

public class PaymentWebhookDto
{
    [Required]
    public string OrderCode { get; set; } = string.Empty;
    [Required]
    public string TransactionCode { get; set; } = string.Empty;
    [Required]
    public decimal Amount { get; set; }
    [Required]
    public string Status { get; set; } = string.Empty; // "Succeeded" | "Failed"
    [Required]
    public string Signature { get; set; } = string.Empty;
    public string? IdempotencyKey { get; set; }
    public string? Provider { get; set; }
}

public class SandboxConfirmPaymentDto
{
    [Required]
    public string OrderCode { get; set; } = string.Empty;
    [Required]
    public string TransactionCode { get; set; } = string.Empty;
    public bool Succeed { get; set; } = true;
    public string? IdempotencyKey { get; set; }
}

public class CouponDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DiscountType { get; set; } = string.Empty;
    public decimal DiscountValue { get; set; }
    public decimal? MaxDiscountAmount { get; set; }
    public decimal? MinOrderAmount { get; set; }
    public int? UsageLimit { get; set; }
    public int UsedCount { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsActive { get; set; }
    public int? CourseId { get; set; }
}

public class CreateCouponDto
{
    [Required, StringLength(50)]
    public string Code { get; set; } = string.Empty;
    [StringLength(500)]
    public string? Description { get; set; }
    public DiscountType DiscountType { get; set; } = DiscountType.Percentage;
    [Range(0.01, 100000000)]
    public decimal DiscountValue { get; set; }
    public decimal? MaxDiscountAmount { get; set; }
    public decimal? MinOrderAmount { get; set; }
    public int? UsageLimit { get; set; }
    public DateTime StartsAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddMonths(1);
    public bool IsActive { get; set; } = true;
    public int? CourseId { get; set; }
}
