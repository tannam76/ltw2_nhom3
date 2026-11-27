# CourseManagement LMS

CourseManagement là hệ thống quản lý khóa học trực tuyến với ASP.NET Core Web API, Entity Framework Core, SQL Server và React/Vite.

## Công nghệ

- Backend: .NET 10, EF Core 10, SQL Server, JWT, Serilog
- Frontend: React 19, TypeScript, Vite, Tailwind CSS, TanStack Query, Recharts
- DevOps: Docker Compose, GitHub Actions
- Thanh toán: Sandbox mock theo interface `IPaymentService`

## Chạy local

### Backend

Yêu cầu .NET 10 SDK và SQL Server.

```powershell
cd d:\laptrinhwweb22222\ltw2_nhom3
dotnet restore CourseManagement.csproj
dotnet ef database update
dotnet run
```

Swagger: `http://localhost:5023/swagger`
Health: `http://localhost:5023/health`

Thiết lập JWT bằng User Secrets:

```powershell
dotnet user-secrets set "Jwt:Key" "<secret-dai-hon-32-ky-tu>"
```

### Frontend

```powershell
cd frontend
npm ci
npm run dev
```

Frontend mặc định: `http://localhost:5173`.

## Chạy bằng Docker Compose

```powershell
docker compose up --build
```

- Frontend: `http://localhost:8080`
- Backend: `http://localhost:5023`
- SQL Server: `localhost,1433`

Đây là môi trường Development demo. Không sử dụng credential Docker mặc định cho production.

## Tài khoản demo

Chỉ seed trong Development:

- Admin: `admin@coursemanagement.vn` / `Admin@123456`
- Giảng viên: xem dữ liệu seed trong `Data/DbSeeder.cs`
- Học viên: xem dữ liệu seed trong `Data/DbSeeder.cs`

## Kiểm thử

```powershell
dotnet test CourseManagement.Tests/CourseManagement.Tests.csproj
cd frontend
npm run lint
npm run build
```

## Thanh toán

Provider mặc định là Sandbox, không thực hiện giao dịch tiền thật. Để tích hợp PayOS/VNPay, triển khai `IPaymentService`, cấu hình callback và xác minh chữ ký webhook bằng secret được quản lý qua environment variables.

## Tài liệu

- Kiến trúc: `docs/ARCHITECTURE.md`
- Cơ sở dữ liệu: `docs/DATABASE.md`
- API: `docs/API.md`
- Use case: `docs/USE_CASE.md`
- Kiểm thử: `docs/TEST_CASES.md`
- Triển khai: `docs/DEPLOYMENT.md`
- Hướng dẫn demo: `docs/DEMO_GUIDE.md`
