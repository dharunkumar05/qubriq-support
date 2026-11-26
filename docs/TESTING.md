# Qubriq Testing Guide

## Test Strategy
- **Dummy data policy:** All dummy/synthetic test records are strictly confined to the test projects (`backend/tests/*` and `frontend/src/tests/*`) and the isolated MySQL test database (`qubriq_test`). Zero dummy data exists in production/dev application code paths.
- **Backend Unit Tests (`Qubriq.UnitTests`):** Pure domain, validation, 3D bin-packing (`BinPacker3DTests`), Dijkstra graph routing (`NetworkGraphAnalyzerTests`), ML.NET training/inference (`MlPipelineTests`), and provider guard tests.
- **Backend Integration Tests (`Qubriq.IntegrationTests`):** Uses `WebApplicationFactory<Program>` against real MySQL `qubriq_test` (auto-reset per test run), including `EndToEndLifecycleTests` covering booking → allocation → 3D load plan → E-Way Bill → dispatch → GPS tracking → delivery confirmation → analytics.
- **Frontend Tests (`Vitest + React Testing Library`):** Component and service tests with `apiClient` mocked inside test files only.

## Running Tests
```powershell
# Backend (Unit + Integration against qubriq_test)
dotnet test backend/Qubriq.slnx

# Frontend (Vitest)
cd frontend
npm test
```

## Latest Test Results
- **Qubriq.UnitTests:** 11 passed, 0 failed
- **Qubriq.IntegrationTests:** 10 passed, 0 failed
- **Frontend Vitest:** 12 passed (11 test files), 0 failed
