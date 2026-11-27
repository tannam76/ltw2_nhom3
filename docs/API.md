# API

Swagger UI có sẵn trong Development tại `/swagger`.

## Nhóm endpoint chính

- `/api/auth`: đăng ký, đăng nhập, refresh, logout, profile, avatar
- `/api/categories`, `/api/courses`, `/api/sections`, `/api/lessons`
- `/api/enrollments`, `/api/progress`, `/api/quizzes`
- `/api/reviews`, `/api/wishlist`, `/api/cart`, `/api/orders`, `/api/payments`
- `/api/coupons`, `/api/certificates`, `/api/notifications`
- `/api/instructor`, `/api/admin`, `/api/users`

## Quy ước

- Dùng Bearer access token trên endpoint protected.
- Response validation lỗi được chuẩn hóa bởi API behavior và exception middleware.
- Endpoint lấy user hiện tại từ claims, không nhận `userId` từ client khi có thể tránh được.
- Danh sách khóa học hỗ trợ tìm kiếm, category, level, price, rating, sort và paging tại backend.
