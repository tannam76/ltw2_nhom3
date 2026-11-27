# Test Cases

## Đã tự động hóa

- Coupon percentage áp dụng mức giảm tối đa
- Coupon fixed không vượt quá subtotal của khóa học
- Coupon hết hạn bị từ chối

## Kịch bản cần chạy integration/E2E

- Đăng ký và đăng nhập 3 role
- Refresh token và logout
- Tạo, sửa, submit review khóa học
- Admin approve/reject khóa học
- Enrollment miễn phí
- Cart add/remove/apply coupon
- Order và payment sandbox
- Idempotent payment confirmation
- Lesson access ownership
- Progress and video position
- Quiz attempt, grading, attempt limit
- Certificate issue và public verify
- Forbidden access and IDOR checks
