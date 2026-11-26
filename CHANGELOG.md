# Changelog

All notable changes to **Qubriq** will be documented in this file.

## [Unreleased]
### Phase 0 — Foundation
- Initialized repository structure, `.gitignore`, `.env.example`, and `docker-compose.yml`.
- Created ASP.NET Core 8 Clean Architecture backend (`Domain`, `Application`, `Infrastructure`, `Api`, `tests`) with EF Core 8 + Pomelo MySQL 8, Serilog, Swagger, global exception handling, and `/health` DB verification.
- Created React + Vite frontend with `apiClient.js`, `AppRoutes.jsx` (lazy-loaded module routes), and responsive layout shell.
