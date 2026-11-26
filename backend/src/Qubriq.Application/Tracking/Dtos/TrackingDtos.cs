namespace Qubriq.Application.Tracking.Dtos;

public record RecordGpsPingRequest(Guid VehicleId, double Latitude, double Longitude, double SpeedKmh, DateTime? RecordedAtUtc = null);
public record GpsPingDto(Guid Id, Guid VehicleId, double Latitude, double Longitude, double SpeedKmh, DateTime RecordedAtUtc);
public record ShipmentTimelineEventDto(Guid Id, Guid ShipmentId, string Status, string Location, string Notes, DateTime OccurredAtUtc);
