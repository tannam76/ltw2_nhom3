# Deployment

## Local

Sử dụng SQL Server local hoặc Docker Compose.
Cấu hình JWT key bằng environment variable hoặc User Secrets.

## Docker Compose

```powershell
docker compose config
docker compose up --build
```

Frontend proxy `/api` tới backend bằng nginx.
SQL Server healthcheck chặn backend trước khi database sẵn sàng.

## Production checklist

- Thay JWT key và database password
- Đặt `ASPNETCORE_ENVIRONMENT=Production`
- Cấu hình HTTPS và CORS thật
- Bật secret provider hoặc Azure Key Vault/AWS Secrets Manager
- Cấu hình payment provider thật và webhook secret
- Backup SQL Server
- Cấu hình health monitoring và log retention
