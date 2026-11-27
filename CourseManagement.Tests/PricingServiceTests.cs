using System;
using CourseManagement.Models;
using CourseManagement.Services;
using Xunit;

namespace CourseManagement.Tests;

public class PricingServiceTests
{
    [Fact]
    public void PercentageCoupon_CalculatesDiscountAndHonorsMaxAmount()
    {
        var course = new Course { Id = 1, Price = 1_000_000m, DiscountPrice = 800_000m };
        var coupon = new Coupon
        {
            Code = "SALE20",
            DiscountType = DiscountType.Percentage,
            DiscountValue = 20m,
            MaxDiscountAmount = 100_000m,
            StartsAt = DateTime.UtcNow.AddDays(-1),
            ExpiresAt = DateTime.UtcNow.AddDays(1),
        };

        var result = PricingService.CalculateCouponDiscount(coupon, [course], 800_000m, DateTime.UtcNow);

        Assert.True(result.IsValid);
        Assert.Equal(100_000m, result.DiscountAmount);
    }

    [Fact]
    public void FixedCoupon_DoesNotExceedEligibleSubtotal()
    {
        var course = new Course { Id = 1, Price = 300_000m };
        var coupon = new Coupon
        {
            Code = "SAVE500",
            DiscountType = DiscountType.FixedAmount,
            DiscountValue = 500_000m,
            CourseId = 1,
            StartsAt = DateTime.UtcNow.AddDays(-1),
            ExpiresAt = DateTime.UtcNow.AddDays(1),
        };

        var result = PricingService.CalculateCouponDiscount(coupon, [course], 300_000m, DateTime.UtcNow);

        Assert.True(result.IsValid);
        Assert.Equal(300_000m, result.DiscountAmount);
    }

    [Fact]
    public void ExpiredCoupon_IsRejected()
    {
        var coupon = new Coupon
        {
            Code = "OLD",
            IsActive = true,
            ExpiresAt = DateTime.UtcNow.AddDays(-1),
        };

        var result = PricingService.CalculateCouponDiscount(coupon, [], 100_000m, DateTime.UtcNow);

        Assert.False(result.IsValid);
        Assert.Equal(0m, result.DiscountAmount);
    }
}
