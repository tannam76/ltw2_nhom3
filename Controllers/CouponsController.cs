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
public class CouponsController(AppDbContext db, IAuditService auditService) : ControllerBase
{
    [Authorize]
    [HttpGet("validate")]
    public async Task<IActionResult> Validate([FromQuery] string code, [FromQuery] decimal subtotal = 0, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { message = "Vui lòng nhập mã giảm giá." });

        var normalized = code.Trim().ToUpperInvariant();
        var coupon = await db.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.Code == normalized, cancellationToken);

        var (isValid, message, discountAmount) = PricingService.CalculateCouponDiscount(coupon, [], subtotal, DateTime.UtcNow);
        if (!isValid)
            return BadRequest(new { valid = false, message });

        return Ok(new
        {
            valid = true,
            message,
            discountAmount,
            coupon = ToDto(coupon!)
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CouponDto>>> GetAll(CancellationToken cancellationToken)
    {
        var coupons = await db.Coupons
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => ToDto(c))
            .ToListAsync(cancellationToken);

        return Ok(coupons);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<CouponDto>> Create([FromBody] CreateCouponDto dto, CancellationToken cancellationToken)
    {
        var code = dto.Code.Trim().ToUpperInvariant();
        if (await db.Coupons.AnyAsync(c => c.Code == code, cancellationToken))
            return Conflict(new { message = $"Mã giảm giá '{code}' đã tồn tại." });

        if (dto.DiscountType == DiscountType.Percentage && dto.DiscountValue > 100)
            return BadRequest(new { message = "Phần trăm giảm giá không được vượt quá 100%." });

        var coupon = new Coupon
        {
            Code = code,
            Description = dto.Description?.Trim(),
            DiscountType = dto.DiscountType,
            DiscountValue = dto.DiscountValue,
            MaxDiscountAmount = dto.MaxDiscountAmount,
            MinOrderAmount = dto.MinOrderAmount,
            UsageLimit = dto.UsageLimit,
            StartsAt = dto.StartsAt.ToUniversalTime(),
            ExpiresAt = dto.ExpiresAt.ToUniversalTime(),
            IsActive = dto.IsActive,
            CourseId = dto.CourseId,
            CreatedAt = DateTime.UtcNow
        };

        db.Coupons.Add(coupon);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync("CreateCoupon", "Coupon", coupon.Id.ToString(),
            $"Tạo mã giảm giá {coupon.Code}", User.GetUserId(), User.GetUserEmail(), HttpContext, cancellationToken);

        return Ok(ToDto(coupon));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<CouponDto>> Update(int id, [FromBody] CreateCouponDto dto, CancellationToken cancellationToken)
    {
        var coupon = await db.Coupons.FindAsync([id], cancellationToken);
        if (coupon is null) return NotFound();

        var code = dto.Code.Trim().ToUpperInvariant();
        if (await db.Coupons.AnyAsync(c => c.Code == code && c.Id != id, cancellationToken))
            return Conflict(new { message = $"Mã giảm giá '{code}' đã được sử dụng." });

        coupon.Code = code;
        coupon.Description = dto.Description?.Trim();
        coupon.DiscountType = dto.DiscountType;
        coupon.DiscountValue = dto.DiscountValue;
        coupon.MaxDiscountAmount = dto.MaxDiscountAmount;
        coupon.MinOrderAmount = dto.MinOrderAmount;
        coupon.UsageLimit = dto.UsageLimit;
        coupon.StartsAt = dto.StartsAt.ToUniversalTime();
        coupon.ExpiresAt = dto.ExpiresAt.ToUniversalTime();
        coupon.IsActive = dto.IsActive;
        coupon.CourseId = dto.CourseId;

        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToDto(coupon));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var coupon = await db.Coupons.FindAsync([id], cancellationToken);
        if (coupon is null) return NotFound();

        db.Coupons.Remove(coupon);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static CouponDto ToDto(Coupon c) => new()
    {
        Id = c.Id,
        Code = c.Code,
        Description = c.Description,
        DiscountType = c.DiscountType.ToString(),
        DiscountValue = c.DiscountValue,
        MaxDiscountAmount = c.MaxDiscountAmount,
        MinOrderAmount = c.MinOrderAmount,
        UsageLimit = c.UsageLimit,
        UsedCount = c.UsedCount,
        StartsAt = c.StartsAt,
        ExpiresAt = c.ExpiresAt,
        IsActive = c.IsActive,
        CourseId = c.CourseId
    };
}
