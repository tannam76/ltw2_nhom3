# Cơ sở dữ liệu

Database chính: SQL Server, quản lý bằng EF Core migrations.

## Nhóm thực thể

- Identity: `User`, `Role`, `UserRole`, `RefreshToken`
- LMS: `Course`, `CourseSection`, `Lesson`, `LessonResource`, `Enrollment`, `LessonProgress`
- Quiz: `Quiz`, `QuizQuestion`, `QuizOption`, `QuizAttempt`, `QuizAnswer`
- Commerce: `Cart`, `CartItem`, `Order`, `OrderItem`, `Payment`, `Coupon`
- Engagement: `Review`, `Wishlist`, `Certificate`, `Notification`
- Governance: `AuditLog`, `SystemSetting`

## Quan hệ chính

```mermaid
erDiagram
    USER ||--o{ USER_ROLE : has
    ROLE ||--o{ USER_ROLE : includes
    USER ||--o{ COURSE : teaches
    CATEGORY ||--o{ COURSE : contains
    COURSE ||--o{ COURSE_SECTION : has
    COURSE_SECTION ||--o{ LESSON : has
    LESSON ||--o{ LESSON_RESOURCE : has
    USER ||--o{ ENROLLMENT : enrolls
    COURSE ||--o{ ENROLLMENT : receives
    ENROLLMENT ||--o{ LESSON_PROGRESS : tracks
    USER ||--o{ ORDER : places
    ORDER ||--|{ ORDER_ITEM : contains
    ORDER ||--o{ PAYMENT : has
    COURSE ||--o{ REVIEW : rated
    USER ||--o{ WISHLIST : saves
```

## Quy tắc nhất quán

- Khóa học trả tiền không được cấp enrollment trước khi payment thành công.
- Enrollment có unique constraint theo `(UserId, CourseId)`.
- Payment có idempotency key để chống xử lý trùng.
- Tiền tệ dùng `decimal`.
- Thời gian lưu UTC.
