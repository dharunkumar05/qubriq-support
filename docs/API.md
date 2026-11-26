# Qubriq API Reference

All protected endpoints require `Authorization: Bearer <accessToken>`.

## Health
- `GET /health` (Public) — Verifies API and MySQL database connectivity.

## Auth & Users
- `POST /api/auth/register` (Public) — `{ fullName, email, password, role }` → `201 Created` (`AuthResponse`)
- `POST /api/auth/login` (Public) — `{ email, password }` → `200 OK` (`AuthResponse`)
- `GET /api/auth/oauth/providers` (Public) — Returns `{ googleEnabled, googleClientId }`
- `POST /api/auth/oauth/{provider}` (Public) — `{ idToken, role? }` → `200 OK` (`AuthResponse`) or `503` if unconfigured
- `POST /api/auth/refresh` (Public) — `{ refreshToken }` → `200 OK` (`AuthResponse`)
- `GET /api/auth/me` (Authenticated) — Current user profile
- `GET /api/users` (`Admin`) — List all users
- `PUT /api/users/{id}/role` (`Admin`) — `{ role }` → Update user role

## Shipment Booking
- `GET /api/shipments` (Authenticated, role-scoped)
- `GET /api/shipments/{id}` (Authenticated, role-scoped)
- `POST /api/shipments` (`Admin`, `Dispatcher`, `BookingCustomer`) — Create booking with cargo items
- `PUT /api/shipments/{id}` (`Admin`, `Dispatcher`, `BookingCustomer`) — Edit `Booked`/`Planned` shipment
- `POST /api/shipments/{id}/cancel` (`Admin`, `Dispatcher`, `BookingCustomer`) — Cancel shipment

## Fleet & Capacity
- `GET /api/fleet/vehicles` (`Admin`, `Dispatcher`) — Vehicles with live weight/volume utilization
- `POST /api/fleet/vehicles` (`Admin`, `Dispatcher`) — Create vehicle
- `PUT /api/fleet/vehicles/{id}` (`Admin`, `Dispatcher`) — Update vehicle
- `DELETE /api/fleet/vehicles/{id}` (`Admin`, `Dispatcher`) — Delete idle vehicle
- `GET /api/fleet/drivers` (`Admin`, `Dispatcher`) — List drivers
- `POST /api/fleet/drivers` (`Admin`, `Dispatcher`) — Create driver
- `POST /api/fleet/vehicles/{id}/assign-driver` (`Admin`, `Dispatcher`) — `{ driverId }`
- `POST /api/fleet/allocate` (`Admin`, `Dispatcher`) — `{ shipmentIds }` → Best-fit allocation

## 3D Load Optimization
- `POST /api/load-plans/optimize` (`Admin`, `Dispatcher`) — `{ vehicleId, stopOrderShipmentIds? }`
- `GET /api/load-plans/{id}` (`Admin`, `Dispatcher`)
- `GET /api/load-plans/vehicle/{vehicleId}` (`Admin`, `Dispatcher`)

## Route Planning
- `POST /api/routes/plan` (`Admin`, `Dispatcher`) — `{ vehicleId, departureUtc? }` (requires `ROUTING_API_KEY`)
- `GET /api/routes/{id}` (`Admin`, `Dispatcher`)
- `GET /api/routes/vehicle/{vehicleId}` (`Admin`, `Dispatcher`)

## E-Way Bill Compliance
- `GET /api/ewaybills` (`Admin`, `Dispatcher`, `BookingCustomer`)
- `POST /api/ewaybills` (`Admin`, `Dispatcher`, `BookingCustomer`)
- `POST /api/ewaybills/{id}/extend` (`Admin`, `Dispatcher`) — `{ newValidUntilUtc, reason }`
- `GET /api/ewaybills/alerts` (`Admin`, `Dispatcher`, `BookingCustomer`)

## Real-Time Tracking
- `POST /api/tracking/gps` (`Admin`, `Dispatcher`) — `{ vehicleId, latitude, longitude, speedKmh }`
- `POST /api/tracking/dispatch/{vehicleId}` (`Admin`, `Dispatcher`) — Marks vehicle & shipments `InTransit`
- `GET /api/tracking/vehicle/{vehicleId}` (Authenticated)
- `GET /api/tracking/shipment/{shipmentId}/timeline` (Authenticated)
- **SignalR Hub:** `/hubs/tracking` (`ReceiveGpsUpdate`, `ReceiveTimelineUpdate`)

## Notifications & Delivery
- `GET /api/notifications` (Authenticated)
- `PUT /api/notifications/{id}/read` (Authenticated)
- `POST /api/shipments/{id}/confirm-delivery` (`Admin`, `Dispatcher`, `ShipmentRecipient`) — `{ method, referenceValue, notes? }`

## AI Predictive Engine (ML.NET)
- `POST /api/ml/train` (`Admin`, `Dispatcher`)
- `GET /api/ml/models` (`Admin`, `Dispatcher`)
- `POST /api/ml/predict/delay` (`Admin`, `Dispatcher`)
- `POST /api/ml/predict/breakdown` (`Admin`, `Dispatcher`)
- `POST /api/ml/predict/exception` (`Admin`, `Dispatcher`)

## Network Disruption Analysis
- `GET /api/network/graph` (`Admin`, `Dispatcher`)
- `POST /api/network/hubs` (`Admin`, `Dispatcher`)
- `POST /api/network/edges` (`Admin`, `Dispatcher`)
- `POST /api/disruptions/analyze` (`Admin`, `Dispatcher`) — `{ disruptionType, targetId }`
- `GET /api/disruptions` (`Admin`, `Dispatcher`)

## Analytics
- `GET /api/analytics/dashboard` (Authenticated, role-scoped)
