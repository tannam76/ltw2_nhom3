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
public class CartController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CartDto>> GetCart(CancellationToken cancellationToken)
    {
        var cart = await GetOrCreateCartAsync(User.GetUserId(), cancellationToken);
        return Ok(await BuildCartDtoAsync(cart, cancellationToken));
    }

    [HttpPost("items")]
    public async Task<ActionResult<CartDto>> AddItem([FromBody] AddToCartDto dto, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var course = await db.Courses.FirstOrDefaultAsync(
            c => c.Id == dto.CourseId && c.Status == CourseStatus.Published, cancellationToken);
        if (course is null)
            return NotFound(new { message = "Khóa học không tồn tại hoặc chưa được xuất bản." });

        var alreadyEnrolled = await db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == dto.CourseId, cancellationToken);
        if (alreadyEnrolled)
            return Conflict(new { message = "Bạn đã sở hữu khóa học này." });

        var cart = await GetOrCreateCartAsync(userId, cancellationToken);
        if (!cart.Items.Any(i => i.CourseId == dto.CourseId))
        {
            db.CartItems.Add(new CartItem
            {
                CartId = cart.Id,
                CourseId = dto.CourseId,
                AddedAt = DateTime.UtcNow
            });
            cart.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }

        cart = await GetOrCreateCartAsync(userId, cancellationToken);
        return Ok(await BuildCartDtoAsync(cart, cancellationToken));
    }

    [HttpDelete("items/{courseId:int}")]
    public async Task<ActionResult<CartDto>> RemoveItem(int courseId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);
        var item = cart.Items.FirstOrDefault(i => i.CourseId == courseId);
        if (item is not null)
        {
            db.CartItems.Remove(item);
            cart.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }

        cart = await GetOrCreateCartAsync(userId, cancellationToken);
        return Ok(await BuildCartDtoAsync(cart, cancellationToken));
    }

    [HttpPost("apply-coupon")]
    public async Task<ActionResult<CartDto>> ApplyCoupon([FromBody] ApplyCouponDto dto, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);

        var code = dto.Code.Trim().ToUpperInvariant();
        var coupon = await db.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.Code == code, cancellationToken);
        var courses = cart.Items.Select(i => i.Course).ToList();
        var subtotal = courses.Sum(c => c.DiscountPrice ?? c.Price);

        var (isValid, message, _) = PricingService.CalculateCouponDiscount(coupon, courses, subtotal, DateTime.UtcNow);
        if (!isValid)
            return BadRequest(new { message });

        cart.CouponCode = code;
        cart.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return Ok(await BuildCartDtoAsync(cart, cancellationToken));
    }

    [HttpDelete("coupon")]
    public async Task<ActionResult<CartDto>> RemoveCoupon(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);
        cart.CouponCode = null;
        cart.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return Ok(await BuildCartDtoAsync(cart, cancellationToken));
    }

    private async Task<Cart> GetOrCreateCartAsync(int userId, CancellationToken ct)
    {
        var cart = await db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Course).ThenInclude(course => course.Instructor)
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        if (cart is not null) return cart;

        cart = new Cart { UserId = userId, UpdatedAt = DateTime.UtcNow };
        db.Carts.Add(cart);
        await db.SaveChangesAsync(ct);

        return await db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Course).ThenInclude(course => course.Instructor)
            .FirstAsync(c => c.Id == cart.Id, ct);
    }

    private async Task<CartDto> BuildCartDtoAsync(Cart cart, CancellationToken ct)
    {
        var courses = cart.Items.Select(i => i.Course).ToList();
        decimal subtotal = courses.Sum(c => c.DiscountPrice ?? c.Price);
        decimal discount = 0m;
        string? couponMsg = null;
        string? activeCode = cart.CouponCode;

        if (!string.IsNullOrWhiteSpace(cart.CouponCode))
        {
            var coupon = await db.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.Code == cart.CouponCode, ct);
            var eval = PricingService.CalculateCouponDiscount(coupon, courses, subtotal, DateTime.UtcNow);
            if (eval.IsValid)
            {
                discount = eval.DiscountAmount;
                couponMsg = eval.Message;
            }
            else
            {
                activeCode = null;
                couponMsg = eval.Message;
            }
        }

        return new CartDto
        {
            Id = cart.Id,
            CouponCode = activeCode,
            CouponMessage = couponMsg,
            SubtotalAmount = subtotal,
            DiscountAmount = discount,
            TotalAmount = Math.Max(0m, subtotal - discount),
            Items = cart.Items.OrderByDescending(i => i.AddedAt).Select(i => new CartItemDto
            {
                Id = i.Id,
                CourseId = i.CourseId,
                Title = i.Course.Title,
                Slug = i.Course.Slug,
                ThumbnailUrl = i.Course.ThumbnailUrl,
                InstructorName = i.Course.Instructor?.FullName ?? string.Empty,
                OriginalPrice = i.Course.Price,
                EffectivePrice = i.Course.DiscountPrice ?? i.Course.Price,
                AddedAt = i.AddedAt
            }).ToList()
        };
    }
}
