# Kiến trúc hệ thống

## Tổng quan

```mermaid
flowchart LR
    Browser[React/Vite] -->|HTTPS/JSON| API[ASP.NET Core API]
    API --> EF[Entity Framework Core]
    EF --> SQL[(SQL Server)]
    API --> Files[Uploads]
    API --> Payment[IPaymentService/Sandbox]
```

## Phân tầng backend

- `Controllers`: API boundary và authorization
- `DTOs`: request/response contracts
- `Models`: EF entities
- `Data`: DbContext và seed data
- `Repositories`: data access cho user/file/question
- `Services`: JWT, pricing, payment, certificate, notification, audit
- `Middleware`: exception handling và request logging

## Bảo mật

- JWT Bearer và refresh token
- `[Authorize]` và role checks tại controller
- Claim-based user identity
- Global exception handling
- Rate limiting cho authentication
- CORS theo whitelist cấu hình

## Frontend

React SPA dùng React Router, TanStack Query, Axios interceptors, React Hook Form và Theme/Auth providers.
