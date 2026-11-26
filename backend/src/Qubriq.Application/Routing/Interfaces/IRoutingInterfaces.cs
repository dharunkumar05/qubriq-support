using Qubriq.Application.Routing.Dtos;

namespace Qubriq.Application.Routing.Interfaces;

public interface IRoutingProvider
{
    Task<RoutingProviderResult> CalculateRouteAsync(IReadOnlyList<RouteWaypoint> waypoints, CancellationToken ct = default);
}

public interface IRoutePlanningService
{
    Task<RoutePlanDto> PlanRouteAsync(PlanRouteRequest request, CancellationToken ct = default);
    Task<RoutePlanDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<RoutePlanDto?> GetLatestForVehicleAsync(Guid vehicleId, CancellationToken ct = default);
}
