using CourseManagement.Models;

namespace CourseManagement.Services;

public static class PricingService
{
    public static (bool IsValid, string? Message, decimal DiscountAmount) CalculateCouponDiscount(
        Coupon? coupon,
        IEnumerable<Course> courses,
        decimal subtotal,
        DateTime utcNow)
    {
        if (coupon is null)
            return (false, "Mã giảm giá không tồn tại.", 0m);

        if (!coupon.IsActive)
            return (false, "Mã giảm giá hiện không hoạt động.", 0m);

        if (coupon.StartsAt > utcNow)
            return (false, "Mã giảm giá chưa đến thời gian áp dụng.", 0m);

        if (coupon.ExpiresAt < utcNow)
            return (false, "Mã giảm giá đã hết hạn.", 0m);

        if (coupon.UsageLimit.HasValue && coupon.UsedCount >= coupon.UsageLimit.Value)
            return (false, "Mã giảm giá đã hết lượt sử dụng.", 0m);

        if (coupon.MinOrderAmount.HasValue && subtotal < coupon.MinOrderAmount.Value)
            return (false, $"Đơn hàng tối thiểu {coupon.MinOrderAmount.Value:N0}đ để áp dụng mã này.", 0m);

        decimal eligibleSubtotal = subtotal;
        if (coupon.CourseId.HasValue)
        {
            var matchingCourse = courses.FirstOrDefault(c => c.Id == coupon.CourseId.Value);
            if (matchingCourse is null)
                return (false, "Mã giảm giá này chỉ áp dụng cho khóa học cụ thể không có trong đơn hàng.", 0m);
            eligibleSubtotal = matchingCourse.DiscountPrice ?? matchingCourse.Price;
        }

        if (eligibleSubtotal <= 0m)
            return (false, "Không có sản phẩm trả phí để áp dụng mã giảm giá.", 0m);

        decimal discount = coupon.DiscountType == DiscountType.Percentage
            ? Math.Round(eligibleSubtotal * (coupon.DiscountValue / 100m), 0)
            : coupon.DiscountValue;

        if (coupon.MaxDiscountAmount.HasValue && discount > coupon.MaxDiscountAmount.Value)
            discount = coupon.MaxDiscountAmount.Value;

        discount = Math.Min(discount, eligibleSubtotal);
        return (true, $"Áp dụng mã {coupon.Code} thành công (-{discount:N0}đ).", discount);
    }
}
