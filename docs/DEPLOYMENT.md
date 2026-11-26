# Qubriq Deployment Guide

## Environment Variables
Configure all required variables in `.env` or your host environment (see `.env.example`):
- **Database:** `MYSQL_HOST`, `MYSQL_PORT`, `MYSQL_DATABASE`, `MYSQL_USER`, `MYSQL_PASSWORD`
- **Bootstrap Admin:** `QUBRIQ_ADMIN_EMAIL`, `QUBRIQ_ADMIN_PASSWORD`, `QUBRIQ_ADMIN_NAME`
- **JWT:** `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_SIGNING_KEY` (minimum 32 characters)
- **OAuth (Optional):** `OAUTH_GOOGLE_CLIENT_ID`, `OAUTH_GOOGLE_CLIENT_SECRET`
- **Routing (Required for `/api/routes/plan`):** `ROUTING_API_KEY` (OpenRouteService)
- **SMTP (Optional):** `SMTP_HOST`, `SMTP_PORT`, `SMTP_USERNAME`, `SMTP_PASSWORD`, `SMTP_FROM_EMAIL`, `SMTP_ENABLE_SSL`

## Build & Run
```powershell
# 1. Start MySQL 8
docker compose up -d

# 2. Publish Backend
dotnet publish backend/src/Qubriq.Api/Qubriq.Api.csproj -c Release -o ./publish/api

# 3. Build Frontend
cd frontend
npm ci
npm run build
```

Serve `frontend/dist/` behind a reverse proxy (Nginx/Caddy/IIS) forwarding `/api`, `/hubs`, and `/health` to the ASP.NET Core Kestrel process.
