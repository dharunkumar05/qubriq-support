namespace Qubriq.Application.LoadPlanning.Dtos;

public record OptimizeLoadPlanRequest(Guid VehicleId, IReadOnlyList<Guid>? StopOrderShipmentIds = null);

public record LoadPlacementDto(
    Guid Id,
    Guid ShipmentId,
    Guid CargoItemId,
    string ItemDescription,
    int StopSequence,
    double XCm,
    double YCm,
    double ZCm,
    double LengthCm,
    double WidthCm,
    double HeightCm,
    double WeightKg,
    string Orientation,
    bool IsFragile);

public record UnplacedLoadItemDto(
    Guid ShipmentId,
    Guid CargoItemId,
    string ItemDescription,
    string Reason);

public record LoadPlanDto(
    Guid Id,
    Guid VehicleId,
    string VehicleRegistrationNumber,
    double VehicleLengthCm,
    double VehicleWidthCm,
    double VehicleHeightCm,
    double TotalWeightKg,
    double WeightUtilizationPct,
    double VolumeUtilizationPct,
    double CenterOfGravityXCm,
    double CenterOfGravityYCm,
    double CenterOfGravityZCm,
    IReadOnlyList<LoadPlacementDto> Placements,
    IReadOnlyList<UnplacedLoadItemDto> UnplacedItems,
    DateTime CreatedAtUtc);
