# Qubriq — AI-Powered Unified Logistics Platform

**Team OxyGen:** Subhodhraj B S, Akshay Sindar A, Dharun Kumar S T

Qubriq is a unified, end-to-end transportation and logistics platform covering shipment booking, fleet & capacity consolidation, priority-based 3D cargo-load optimization, multi-stop route planning, E-Way Bill compliance monitoring, real-time GPS tracking via SignalR + Leaflet, delivery confirmation, ML.NET predictive risk analytics, and graph-based network disruption recovery.

## Tech Stack
- **Frontend:** React.js (Vite), HTML, CSS, JavaScript, Three.js, Leaflet, SignalR Client
- **Backend:** C# / ASP.NET Core 8 Web API, Entity Framework Core 8 + Pomelo MySQL 8, FluentValidation, Serilog, Swagger
- **Database:** MySQL 8
- **ML:** ML.NET (`Microsoft.ML` 3.0.1)
- **Auth:** JWT Bearer + Refresh Tokens, Role-Based Access Control (`Admin`, `Dispatcher`, `BookingCustomer`, `ShipmentRecipient`), Google OAuth 2.0

## Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/) (or .NET 10 SDK targeting `net8.0`)
- [Node.js 20+](https://nodejs.org/)
- [MySQL 8](https://dev.mysql.com/) (or Docker via `docker-compose.yml`)

## Quick Start
1. **Configure environment:**
   ```bash
   cp .env.example .env
   # Edit .env with your MySQL credentials, JWT_SIGNING_KEY, and optional OAuth/Routing/SMTP keys
   ```
2. **Start MySQL 8 (if using Docker):**
   ```bash
   docker compose up -d
   ```
3. **Apply EF Core migrations:**
   ```bash
   dotnet tool restore
   dotnet tool run dotnet-ef database update --project backend/src/Qubriq.Infrastructure --startup-project backend/src/Qubriq.Api
   ```
4. **Run Backend API (`http://localhost:5080`):**
   ```bash
   dotnet run --project backend/src/Qubriq.Api
   ```
5. **Run Frontend (`http://localhost:5173`):**
   ```bash
   cd frontend
   npm install
   npm run dev
   ```

## Creating the First Admin
Qubriq contains **no dummy operational data**. On first startup, `BootstrapSeeder` creates the 4 system roles and checks `QUBRIQ_ADMIN_EMAIL`, `QUBRIQ_ADMIN_PASSWORD`, and `QUBRIQ_ADMIN_NAME` in `.env` / environment variables. If no `Admin` exists, it creates the initial Admin account from those environment variables.

## Documentation Index
- [Architecture](docs/ARCHITECTURE.md)
- [Database ERD & Schema](docs/DATABASE.md)
- [API Reference](docs/API.md)
- [End-to-End Workflow](docs/WORKFLOW.md)
- [ML.NET Predictive Engine](docs/ML.md)
- [Testing Guide](docs/TESTING.md)
- [Security & Hygiene](docs/SECURITY.md)
- [Deployment Guide](docs/DEPLOYMENT.md)
