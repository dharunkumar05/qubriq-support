using Microsoft.EntityFrameworkCore;
using Qubriq.Application.Routing.Dtos;
using Qubriq.Application.Routing.Interfaces;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Routing;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.Infrastructure.Persistence;

namespace Qubriq.Infrastructure.Routing;

public class RoutePlanningService : IRoutePlanningService
{
    private readonly QubriqDbContext _db;
    private readonly IRoutingProvider _routingProvider;

    public RoutePlanningService(QubriqDbContext db, IRoutingProvider routingProvider)
    {
        _db = db;
        _routingProvider = routingProvider;
    }

    public async Task<RoutePlanDto> PlanRouteAsync(PlanRouteRequest request, CancellationToken ct = default)
    {
        var vehicle = await _db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == request.VehicleId, ct)
                      ?? throw new DomainException("Vehicle not found.", 404);

        var shipments = await _db.Shipments.AsNoTracking()
            .Where(s => s.AssignedVehicleId == vehicle.Id &&
                        s.Status != ShipmentStatus.Delivered &&
                        s.Status != ShipmentStatus.Cancelled)
            .OrderBy(s => s.DeliveryDeadlineUtc)
            .ThenByDescending(s => s.Priority)
            .ToListAsync(ct);

        if (shipments.Count == 0)
        {
            throw new DomainException("No active shipments assigned to this vehicle.", 400);
        }

        var orderedStops = new List<(Guid ShipmentId, string Name, double Lat, double Lng, string Type, DateTime Deadline)>();
        foreach (var s in shipments)
        {
            orderedStops.Add((s.Id, s.PickupLocation, s.PickupLatitude, s.PickupLongitude, "Pickup", s.DeliveryDeadlineUtc));
        }
        foreach (var s in shipments)
        {
            orderedStops.Add((s.Id, s.DropLocation, s.DropLatitude, s.DropLongitude, "Drop", s.DeliveryDeadlineUtc));
        }

        var waypoints = orderedStops.Select(st => new RouteWaypoint(st.Lat, st.Lng, st.Name)).ToList();
        var result = await _routingProvider.CalculateRouteAsync(waypoints, ct);

        var departure = request.DepartureUtc ?? DateTime.UtcNow;
        var currentTime = departure;
        var routeStops = new List<RouteStop>();

        for (int i = 0; i < orderedStops.Count; i++)
        {
            if (i > 0 && i - 1 < result.Legs.Count)
            {
                currentTime = currentTime.AddMinutes(result.Legs[i - 1].DurationMinutes);
            }
            var st = orderedStops[i];
            routeStops.Add(new RouteStop
            {
                ShipmentId = st.ShipmentId,
                SequenceOrder = i + 1,
                LocationName = st.Name,
                Latitude = st.Lat,
                Longitude = st.Lng,
                StopType = st.Type,
                EstimatedArrivalUtc = currentTime,
                DeadlineUtc = st.Deadline,
                IsDeadlineMet = currentTime <= st.Deadline
            });
        }

        var eta = departure.AddMinutes(result.TotalDurationMinutes);
        var plan = new RoutePlan
        {
            VehicleId = vehicle.Id,
            TotalDistanceKm = result.TotalDistanceKm,
            EstimatedDurationMinutes = result.TotalDurationMinutes,
            EstimatedArrivalUtc = eta,
            ProviderName = result.ProviderName,
            Stops = routeStops
        };

        _db.RoutePlans.Add(plan);
        await _db.SaveChangesAsync(ct);
        return ToDto(plan);
    }

    public async Task<RoutePlanDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var plan = await _db.RoutePlans.Include(r => r.Stops.OrderBy(s => s.SequenceOrder))
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new DomainException("Route plan not found.", 404);
        return ToDto(plan);
    }

    public async Task<RoutePlanDto?> GetLatestForVehicleAsync(Guid vehicleId, CancellationToken ct = default)
    {
        var plan = await _db.RoutePlans.Include(r => r.Stops.OrderBy(s => s.SequenceOrder))
            .AsNoTracking()
            .Where(r => r.VehicleId == vehicleId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .FirstOrDefaultAsync(ct);
        return plan == null ? null : ToDto(plan);
    }

    private static RoutePlanDto ToDto(RoutePlan rp) => new(
        rp.Id,
        rp.VehicleId,
        rp.TotalDistanceKm,
        rp.EstimatedDurationMinutes,
        rp.EstimatedArrivalUtc,
        rp.ProviderName,
        rp.Stops.OrderBy(s => s.SequenceOrder).Select(s => new RouteStopDto(
            s.Id, s.ShipmentId, s.SequenceOrder, s.LocationName, s.Latitude, s.Longitude,
            s.StopType, s.EstimatedArrivalUtc, s.DeadlineUtc, s.IsDeadlineMet)).ToList(),
        rp.CreatedAtUtc);
}
