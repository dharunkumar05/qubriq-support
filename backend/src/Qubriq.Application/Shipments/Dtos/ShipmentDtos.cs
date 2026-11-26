using Qubriq.Domain.Entities.Shipments;

namespace Qubriq.Application.Shipments.Dtos;

public record CargoItemRequest(
    string Description,
    double WeightKg,
    double LengthCm,
    double WidthCm,
    double HeightCm,
    int Quantity,
    bool IsFragile,
    bool IsStackable);

public record CargoItemDto(
    Guid Id,
    string Description,
    double WeightKg,
    double LengthCm,
    double WidthCm,
    double HeightCm,
    int Quantity,
    bool IsFragile,
    bool IsStackable);

public record CreateShipmentRequest(
    string SenderName,
    string RecipientName,
    string RecipientEmail,
    string PickupLocation,
    string DropLocation,
    double PickupLatitude,
    double PickupLongitude,
    double DropLatitude,
    double DropLongitude,
    ShipmentPriority Priority,
    DateTime DeliveryDeadlineUtc,
    IReadOnlyList<CargoItemRequest> CargoItems);

public record UpdateShipmentRequest(
    string SenderName,
    string RecipientName,
    string RecipientEmail,
    string PickupLocation,
    string DropLocation,
    double PickupLatitude,
    double PickupLongitude,
    double DropLatitude,
    double DropLongitude,
    ShipmentPriority Priority,
    DateTime DeliveryDeadlineUtc,
    IReadOnlyList<CargoItemRequest> CargoItems);

public record ShipmentDto(
    Guid Id,
    string TrackingCode,
    Guid CustomerUserId,
    string SenderName,
    string RecipientName,
    string RecipientEmail,
    string PickupLocation,
    string DropLocation,
    double PickupLatitude,
    double PickupLongitude,
    double DropLatitude,
    double DropLongitude,
    string Priority,
    string Status,
    DateTime DeliveryDeadlineUtc,
    Guid? AssignedVehicleId,
    double TotalWeightKg,
    double TotalVolumeCm3,
    IReadOnlyList<CargoItemDto> CargoItems,
    DateTime CreatedAtUtc);
