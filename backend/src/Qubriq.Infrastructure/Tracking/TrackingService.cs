using Microsoft.EntityFrameworkCore;
using Qubriq.Application.Tracking.Dtos;
using Qubriq.Application.Tracking.Interfaces;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Fleet;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.Domain.Entities.Tracking;
using Qubriq.Infrastructure.Persistence;

namespace Qubriq.Infrastructure.Tracking;

public class TrackingService : ITrackingService
{
    private readonly QubriqDbContext _db;
    private readonly ITrackingNotifier _notifier;

    public TrackingService(QubriqDbContext db, ITrackingNotifier notifier)
    {
        _db = db;
        _notifier = notifier;
    }

    public async Task<GpsPingDto> RecordGpsPingAsync(RecordGpsPingRequest request, CancellationToken ct = default)
    {
        var vehicleExists = await _db.Vehicles.AnyAsync(v => v.Id == request.VehicleId, ct);
        if (!vehicleExists) throw new DomainException("Vehicle not found.", 404);

        var ping = new GpsPing
        {
            VehicleId = request.VehicleId,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            SpeedKmh = request.SpeedKmh,
            RecordedAtUtc = request.RecordedAtUtc ?? DateTime.UtcNow
        };
        _db.GpsPings.Add(ping);
        await _db.SaveChangesAsync(ct);

        var dto = new GpsPingDto(ping.Id, ping.VehicleId, ping.Latitude, ping.Longitude, ping.SpeedKmh, ping.RecordedAtUtc);
        await _notifier.BroadcastGpsAsync(dto, ct);
        return dto;
    }

    public async Task<IReadOnlyList<GpsPingDto>> GetVehiclePingsAsync(Guid vehicleId, CancellationToken ct = default)
    {
        var pings = await _db.GpsPings.AsNoTracking()
            .Where(p => p.VehicleId == vehicleId)
            .OrderByDescending(p => p.RecordedAtUtc)
            .Take(100)
            .ToListAsync(ct);
        return pings.Select(p => new GpsPingDto(p.Id, p.VehicleId, p.Latitude, p.Longitude, p.SpeedKmh, p.RecordedAtUtc)).ToList();
    }

    public async Task<IReadOnlyList<ShipmentTimelineEventDto>> GetShipmentTimelineAsync(Guid shipmentId, CancellationToken ct = default)
    {
        var events = await _db.ShipmentTimelineEvents.AsNoTracking()
            .Where(e => e.ShipmentId == shipmentId)
            .OrderByDescending(e => e.OccurredAtUtc)
            .ToListAsync(ct);
        return events.Select(e => new ShipmentTimelineEventDto(e.Id, e.ShipmentId, e.Status, e.Location, e.Notes, e.OccurredAtUtc)).ToList();
    }

    public async Task<int> DispatchVehicleAsync(Guid vehicleId, CancellationToken ct = default)
    {
        var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId, ct)
                      ?? throw new DomainException("Vehicle not found.", 404);

        var shipments = await _db.Shipments
            .Where(s => s.AssignedVehicleId == vehicleId &&
                        (s.Status == ShipmentStatus.Planned || s.Status == ShipmentStatus.Loaded))
            .ToListAsync(ct);

        if (shipments.Count == 0)
            throw new DomainException("No planned or loaded shipments assigned to this vehicle.", 400);

        vehicle.Status = VehicleStatus.InTransit;
        vehicle.UpdatedAtUtc = DateTime.UtcNow;

        var newEvents = new List<ShipmentTimelineEvent>();
        foreach (var s in shipments)
        {
            s.Status = ShipmentStatus.InTransit;
            s.UpdatedAtUtc = DateTime.UtcNow;
            var evt = new ShipmentTimelineEvent
            {
                ShipmentId = s.Id,
                Status = ShipmentStatus.InTransit.ToString(),
                Location = s.PickupLocation,
                Notes = $"Dispatched on vehicle {vehicle.RegistrationNumber}."
            };
            _db.ShipmentTimelineEvents.Add(evt);
            newEvents.Add(evt);
        }

        await _db.SaveChangesAsync(ct);

        foreach (var evt in newEvents)
        {
            await _notifier.BroadcastTimelineAsync(
                new ShipmentTimelineEventDto(evt.Id, evt.ShipmentId, evt.Status, evt.Location, evt.Notes, evt.OccurredAtUtc), ct);
        }

        return shipments.Count;
    }
}
