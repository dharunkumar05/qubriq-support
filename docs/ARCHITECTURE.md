# Qubriq Architecture

## Layered Backend Structure
Qubriq follows Clean Architecture with strict dependency direction (`Api → Infrastructure → Application → Domain`, plus `Infrastructure → Qubriq.ML`):

```mermaid
flowchart TD
    UI["React + Vite Frontend<br/>(Three.js, Leaflet, SignalR)"] -->|/api & /hubs| API["Qubriq.Api<br/>(Controllers, SignalR Hub, Middleware)"]
    API --> INFRA["Qubriq.Infrastructure<br/>(EF Core, Services, Background Jobs, Providers)"]
    INFRA --> APP["Qubriq.Application<br/>(DTOs, Validators, Interfaces, BinPacker3D, GraphAnalyzer)"]
    INFRA --> ML["Qubriq.ML<br/>(ML.NET Training & Inference)"]
    APP --> DOM["Qubriq.Domain<br/>(Entities, Roles, DomainException)"]
    INFRA --> DB[("MySQL 8<br/>(qubriq / qubriq_test)")]
```

## Module Interaction & Data Flow
1. **Auth (`AuthController` / `AuthService`)**: Issues JWT access tokens + refresh tokens; validates Google OAuth ID tokens when configured.
2. **Shipments (`ShipmentsController` / `ShipmentService`)**: Persists bookings and cargo items; enforces role-scoped visibility.
3. **Fleet (`FleetController` / `FleetService`)**: Manages vehicles/drivers and runs best-fit capacity consolidation (weight + volume).
4. **Load Planning (`LoadPlansController` / `BinPacker3D`)**: Computes 3D coordinates `(x, y, z)` respecting LIFO unloading order, weight distribution, and fragility.
5. **Routing (`RoutesController` / `OpenRouteServiceProvider`)**: Sequences multi-stop pickup/drop waypoints via `IRoutingProvider`.
6. **Compliance (`EWayBillsController` / `EWayBillMonitorJob`)**: Compares E-Way Bill validity against predicted delivery and raises alerts periodically.
7. **Tracking (`TrackingController` / `TrackingHub`)**: Ingests GPS pings and broadcasts real-time updates over SignalR.
8. **Delivery (`DeliveryController` / `SmtpEmailSender`)**: Confirms delivery (OTP/Signature/PhotoRef), closes shipments, frees vehicles, and sends notifications.
9. **ML Engine (`MlController` / `LogisticsMlEngine`)**: Reads real MySQL operational history to train/serve ML.NET binary classifiers.
10. **Disruptions (`DisruptionsController` / `NetworkGraphAnalyzer`)**: Uses Dijkstra shortest-path on the hub/edge graph to recommend recovery plans.
11. **Analytics (`AnalyticsController`)**: Aggregates role-specific KPIs directly from MySQL.
