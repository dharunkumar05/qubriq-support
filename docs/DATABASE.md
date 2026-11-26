# Qubriq Database Schema (MySQL 8)

## Entity-Relationship Diagram

```mermaid
erDiagram
    Role ||--o{ User : assigns
    User ||--o{ RefreshToken : owns
    User ||--o{ ExternalLogin : links
    User ||--o{ Shipment : books
    User ||--o{ Notification : receives
    Shipment ||--|{ CargoItem : contains
    Shipment ||--o| EWayBill : governed_by
    Shipment ||--o| DeliveryConfirmation : closed_by
    Shipment ||--o{ ShipmentTimelineEvent : records
    Vehicle ||--o| Driver : assigned_to
    Vehicle ||--o{ LoadPlan : carries
    Vehicle ||--o{ RoutePlan : follows
    Vehicle ||--o{ GpsPing : emits
    LoadPlan ||--|{ LoadPlacement : places
    LoadPlan ||--o{ UnplacedLoadItem : rejects
    RoutePlan ||--|{ RouteStop : visits
    EWayBill ||--o{ ComplianceAlert : raises
    Hub ||--o{ NetworkEdge : connects
```

## Tables
| Table | Purpose |
|---|---|
| `Roles` | System roles (`Admin`, `Dispatcher`, `BookingCustomer`, `ShipmentRecipient`). |
| `Users` | User accounts, hashed passwords (nullable for OAuth-only), role FK. |
| `RefreshTokens` | Rotated 7-day refresh tokens. |
| `ExternalLogins` | Linked OAuth provider subjects (`Google`). |
| `Shipments` | Bookings, pickup/drop locations & coordinates, priority, status, deadline. |
| `CargoItems` | Individual cargo dimensions (L/W/H cm), weight kg, quantity, fragility, stackability. |
| `Vehicles` | Fleet vehicles with unique `RegistrationNumber`, weight & cargo bay dimensions. |
| `Drivers` | Driver profiles with unique `LicenseNumber` and availability. |
| `LoadPlans` | 3D load optimization headers with weight/volume utilization and center of gravity. |
| `LoadPlacements` | 3D box coordinates `(XCm, YCm, ZCm)`, orientation, and stop sequence. |
| `UnplacedLoadItems` | Items excluded from a load plan with explicit reasons. |
| `RoutePlans` | Multi-stop route headers with total distance, duration, ETA, and provider name. |
| `RouteStops` | Ordered pickup/drop stops with ETA and deadline compliance flag. |
| `EWayBills` | E-Way Bill numbers, validity windows, status (`Valid`, `AtRisk`, `Expired`), extensions. |
| `ComplianceAlerts` | Active/resolved E-Way Bill alerts. |
| `GpsPings` | Vehicle latitude, longitude, speed, and timestamp telemetry. |
| `ShipmentTimelineEvents` | Audit trail of shipment lifecycle transitions. |
| `Notifications` | In-app user notifications. |
| `DeliveryConfirmations` | Recipient OTP/Signature/PhotoRef delivery proof. |
| `MlModelVersions` | Trained ML.NET model metadata (version, file path, accuracy, AUC, F1). |
| `Hubs` | Logistics network graph nodes. |
| `NetworkEdges` | Weighted graph connections between hubs. |
| `DisruptionEvents` | Recorded hub/route/vehicle disruption analyses and recovery summaries. |
