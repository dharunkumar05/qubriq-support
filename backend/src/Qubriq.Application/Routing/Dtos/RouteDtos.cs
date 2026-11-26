namespace Qubriq.Application.Routing.Dtos;

public record PlanRouteRequest(Guid VehicleId, DateTime? DepartureUtc = null);

public record RouteStopDto(
    Guid Id,
    Guid ShipmentId,
    int SequenceOrder,
    string LocationName,
    double Latitude,
    double Longitude,
    string StopType,
    DateTime EstimatedArrivalUtc,
    DateTime DeadlineUtc,
    bool IsDeadlineMet);

public record RoutePlanDto(
    Guid Id,
    Guid VehicleId,
    double TotalDistanceKm,
    double EstimatedDurationMinutes,
    DateTime EstimatedArrivalUtc,
    string ProviderName,
    IReadOnlyList<RouteStopDto> Stops,
    DateTime CreatedAtUtc);

public record RouteWaypoint(double Latitude, double Longitude, string Name);
public record RouteLegEstimate(double DistanceKm, double DurationMinutes);
public record RoutingProviderResult(
    string ProviderName,
    double TotalDistanceKm,
    double TotalDurationMinutes,
    IReadOnlyList<RouteLegEstimate> Legs);
