# Qubriq End-to-End Transportation Workflow

This document describes the complete lifecycle of a shipment in Qubriq, step by step per role, from booking through delivery confirmation and analytics.

## 1. End-to-End Sequence Diagram

```mermaid
sequenceDiagram
    actor C as Booking Customer
    actor D as Dispatcher
    actor R as Shipment Recipient
    participant API as Qubriq API
    participant DB as MySQL 8
    participant Hub as SignalR Hub

    C->>API: POST /api/shipments (Booked)
    API->>DB: Save Shipment + CargoItems
    D->>API: POST /api/fleet/allocate
    API->>DB: Best-fit vehicle match (Planned)
    D->>API: POST /api/load-plans/optimize
    API->>DB: 3D BinPacker3D placements (Loaded)
    D->>API: POST /api/routes/plan
    API->>DB: Multi-stop RoutePlan + ETAs
    D->>API: POST /api/ewaybills
    API->>DB: Validate E-Way Bill vs ETA
    D->>API: POST /api/tracking/dispatch/{vehicleId}
    API->>Hub: Broadcast Timeline (InTransit)
    D->>API: POST /api/tracking/gps
    API->>Hub: Broadcast Live GPS Ping
    R->>API: POST /api/shipments/{id}/confirm-delivery
    API->>DB: Close Shipment (Delivered) + Free Vehicle + Notify Customer
```

## 2. Step-by-Step Role Workflow

### Step 1: Authentication & Role Selection
- Users sign in on the Landing Page using email/password or Google OAuth (`POST /api/auth/login` or `POST /api/auth/oauth/google`), or register with a role (`Dispatcher`, `BookingCustomer`, `ShipmentRecipient`).
- `Admin` manages user roles on `/users` (`PUT /api/users/{id}/role`).

### Step 2: Shipment Booking (`BookingCustomer` / `Dispatcher` / `Admin`)
- Customer navigates to **Shipment Booking** (`/bookings`) and submits sender/recipient details, pickup/drop locations & coordinates, priority (`Standard`, `Express`, `Critical`), deadline, and cargo items (weight kg, L/W/H cm, quantity, fragile, stackable).
- Shipment is created in `Booked` status with a unique `QBQ-YYYYMMDD-XXXXXX` tracking code.

### Step 3: Fleet & Capacity Planning (`Dispatcher` / `Admin`)
- Dispatcher registers vehicles (`POST /api/fleet/vehicles`) and drivers (`POST /api/fleet/drivers`), and assigns drivers to vehicles.
- In the **Capacity Consolidation Engine**, Dispatcher selects `Booked` shipments and clicks **Allocate Selected** (`POST /api/fleet/allocate`).
- The engine assigns each shipment to the best-fit vehicle with sufficient remaining weight AND volume, transitioning shipments to `Planned`.

### Step 4: 3D Load Optimization (`Dispatcher` / `Admin`)
- Dispatcher opens **3D Load Optimization** (`/load-plan`), selects the vehicle, and clicks **Optimize 3D Load** (`POST /api/load-plans/optimize`).
- `BinPacker3D` places last-drop items closest to the cab (`X = 0`), heavier non-fragile items on the floor (`Y = 0`), and renders the Three.js 3D container with per-stop color legend. Shipments transition to `Loaded`.

### Step 5: Route Planning (`Dispatcher` / `Admin`)
- Dispatcher opens **Route Planning** (`/routes`) and clicks **Compute Route** (`POST /api/routes/plan`).
- `RoutePlanningService` sequences pickup and drop stops by deadline/priority and calls `OpenRouteServiceProvider` (using `ROUTING_API_KEY`).

### Step 6: E-Way Bill Compliance (`Dispatcher` / `BookingCustomer`)
- On **E-Way Bill Compliance** (`/ewaybills`), the E-Way Bill number and validity window are registered (`POST /api/ewaybills`).
- `EWayBillMonitorJob` periodically compares validity against predicted delivery time, raising `AtRisk` or `Expired` alerts. Dispatchers can extend validity (`POST /api/ewaybills/{id}/extend`).

### Step 7: Dispatch & Real-Time Tracking (`Dispatcher` / `Customer` / `Recipient`)
- Dispatcher clicks **Dispatch Vehicle** (`POST /api/tracking/dispatch/{vehicleId}`), transitioning shipments to `InTransit`.
- GPS telemetry (`POST /api/tracking/gps`) streams live to all connected clients via SignalR (`/hubs/tracking`) and updates the Leaflet + OpenStreetMap view on `/tracking`.

### Step 8: Disruption Handling (`Dispatcher` / `Admin`)
```mermaid
sequenceDiagram
    actor D as Dispatcher
    participant API as DisruptionsController
    participant G as NetworkGraphAnalyzer
    D->>API: POST /api/disruptions/analyze (HubFailure / RouteBlocked / VehicleBreakdown)
    API->>G: FindShortestPath excluding failed node/edge
    G-->>API: Alternative Hub Path + Distance
    API-->>D: Affected Shipments + Recovery Plan (Reroute / Reassign / E-Way Risk)
```

### Step 9: Delivery Confirmation & Notifications (`ShipmentRecipient`)
- Recipient opens **Delivery & Notifications** (`/delivery`), selects the incoming shipment, enters OTP/Signature/PhotoRef (`POST /api/shipments/{id}/confirm-delivery`).
- Shipment closes as `Delivered`, the vehicle becomes `Available` (if no other active shipments remain), and the booking customer receives an in-app + SMTP email notification.

### Step 10: Analytics & Predictive Risk (`All Roles` / `Dispatcher`)
- Every role sees scoped KPIs on `/dashboard` (`GET /api/analytics/dashboard`).
- Dispatchers and Admins train and query ML.NET risk models on `/predictions`.
