# Use Case

```mermaid
useCaseDiagram
actor Student
actor Instructor
actor Admin
Student --> (Dang ky hoc)
Student --> (Mua khoa hoc)
Student --> (Hoc bai giang)
Student --> (Lam quiz)
Student --> (Nhan chung chi)
Instructor --> (Tao khoa hoc)
Instructor --> (Gui duyet)
Instructor --> (Quan ly hoc vien)
Admin --> (Duyet khoa hoc)
Admin --> (Quan ly nguoi dung)
Admin --> (Quan ly thanh toan)
```

## Quy trình khóa học

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> PendingReview
    PendingReview --> Published
    PendingReview --> Rejected
    Rejected --> Draft
    Published --> Archived
```

## Quy trình thanh toán

```mermaid
sequenceDiagram
participant Student
participant Frontend
participant API
participant Payment as Payment Service
participant DB
Student->>Frontend: Tao don hang
Frontend->>API: POST /api/orders
API->>DB: Tao Order Pending
API->>Payment: Create payment
Payment-->>API: Transaction va payment URL
API-->>Frontend: Thong tin thanh toan
Student->>Payment: Xac nhan Sandbox
Payment->>API: Webhook/Confirm
API->>DB: Cap nhat Payment va Order Paid
API->>DB: Idempotent grant Enrollment
```
