# Changelog

All notable changes to **Qubriq** will be documented in this file.

## [Unreleased]
### Phase 0 — Foundation
- Initialized repository structure, `.gitignore`, `.env.example`, and `docker-compose.yml`.
- Created ASP.NET Core 8 Clean Architecture backend (`Domain`, `Application`, `Infrastructure`, `Api`, `tests`) with EF Core 8 + Pomelo MySQL 8, Serilog, Swagger, global exception handling, and `/health` DB verification.
- Created React + Vite frontend with `apiClient.js`, `AppRoutes.jsx` (lazy-loaded module routes), and responsive layout shell.

### Phase 1 — Auth, OAuth & User Management
- Implemented `Role`, `User`, `RefreshToken`, and `ExternalLogin` entities with EF Core `InitialAuth` migration.
- Added JWT bearer authentication, refresh tokens, Google OAuth 2.0 ID-token validation, and `BootstrapSeeder` (roles + env-var Admin).
- Built `LandingPage` (Sign In / Register / Role Selection / Google OAuth) and Admin `UsersPage`.

### Phase 2 — Shipment Booking
- Implemented `Shipment` and `CargoItem` entities with EF Core `AddShipments` migration.
- Added role-scoped shipment CRUD, status lifecycle (`Booked → Planned → Loaded → InTransit → Delivered / Exception / Cancelled`), and cancellation endpoint.
- Built `BookingsPage` with dynamic cargo item entry and empty/error/loading states.

### Phase 3 — Fleet & Capacity Planning
- Implemented `Vehicle` and `Driver` entities with EF Core `AddFleet` migration.
- Added Vehicle/Driver CRUD, driver assignment, and best-fit capacity consolidation engine (weight + volume utilization).
- Built `FleetPage` with vehicle/driver management, utilization display, and shipment allocation.

### Phase 4 — 3D Load Optimization
- Implemented `LoadPlan`, `LoadPlacement`, and `UnplacedLoadItem` entities with `AddLoadPlanning` migration.
- Implemented `BinPacker3D` (last-drop-first-in unloading sequence, axle/floor weight distribution, fragility/stackability rules, rotation).
- Built `CargoViewer3D` (Three.js interactive 3D cargo bay) and `LoadPlanPage` with per-stop color legend.

### Phase 5 — Route Planning
- Implemented `RoutePlan` and `RouteStop` entities with `AddRouting` migration.
- Added `IRoutingProvider`, `OpenRouteServiceProvider` (fails clearly with 503 if `ROUTING_API_KEY` is unconfigured), and `RoutePlanningService`.
- Built `RoutesPage` for multi-stop deadline-aware route computation.

### Phase 6 — E-Way Bill Compliance
- Implemented `EWayBill` and `ComplianceAlert` entities with `AddCompliance` migration.
- Added validity evaluation against predicted delivery, extension workflow, and `EWayBillMonitorJob` background evaluator.
- Built `EWayBillsPage` with registration, extension actions, and active alert monitoring.

### Phase 7 — Real-Time Tracking
- Implemented `GpsPing` and `ShipmentTimelineEvent` entities with `AddTracking` migration.
- Added GPS telemetry ingestion, vehicle dispatch, and SignalR `TrackingHub` (`/hubs/tracking`).
- Built `TrackingPage` with Leaflet + OpenStreetMap live map, SignalR updates, and shipment timeline.

### Phase 8 — Notifications & Delivery Confirmation
- Implemented `Notification` and `DeliveryConfirmation` entities with `AddDelivery` migration.
- Added configurable `SmtpEmailSender`, in-app notifications, and recipient delivery confirmation (OTP/Signature/PhotoRef) that closes shipments and frees vehicles.
- Built `DeliveryPage` for notifications and delivery confirmation.

### Phase 9 — AI Predictive Engine (ML.NET)
- Implemented `Qubriq.ML` (`LogisticsMlEngine`) for delivery delay, vehicle breakdown, and shipment exception binary classification.
- Added `MlModelVersion` registry in MySQL, training pipeline from real MySQL history, and `insufficient_data` guard.
- Built `PredictionsPage` for training, model metrics registry, and risk inference.

### Phase 10 — Network Disruption Analysis
- Implemented `Hub`, `NetworkEdge`, and `DisruptionEvent` entities with `AddDisruptions` migration.
- Added `NetworkGraphAnalyzer` (Dijkstra shortest-path rerouting excluding failed hubs/edges) and `DisruptionService`.
- Built `DisruptionsPage` for hub/edge topology management and disruption recovery simulation.

### Phase 11 — Dashboards & Analytics
- Implemented `AnalyticsController` (`/api/analytics/dashboard`) and `DashboardPage` with role-scoped KPIs.
- Added `EndToEndLifecycleTests` covering booking → allocation → 3D load plan → E-Way Bill → dispatch → GPS tracking → delivery confirmation → analytics.

### Phase 12 — Documentation & Final Verification
- Added `README.md` and complete documentation suite in `docs/` (`ARCHITECTURE.md`, `DATABASE.md`, `API.md`, `WORKFLOW.md`, `ML.md`, `TESTING.md`, `SECURITY.md`, `DEPLOYMENT.md`).
- Verified zero secrets and zero dummy data in application source paths.
