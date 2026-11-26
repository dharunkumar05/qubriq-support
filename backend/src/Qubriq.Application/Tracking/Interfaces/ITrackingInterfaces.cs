using Qubriq.Application.Tracking.Dtos;

namespace Qubriq.Application.Tracking.Interfaces;

public interface ITrackingService
{
    Task<GpsPingDto> RecordGpsPingAsync(RecordGpsPingRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<GpsPingDto>> GetVehiclePingsAsync(Guid vehicleId, CancellationToken ct = default);
    Task<IReadOnlyList<ShipmentTimelineEventDto>> GetShipmentTimelineAsync(Guid shipmentId, CancellationToken ct = default);
    Task<int> DispatchVehicleAsync(Guid vehicleId, CancellationToken ct = default);
}

public interface ITrackingNotifier
{
    Task BroadcastGpsAsync(GpsPingDto ping, CancellationToken ct = default);
    Task BroadcastTimelineAsync(ShipmentTimelineEventDto evt, CancellationToken ct = default);
}
