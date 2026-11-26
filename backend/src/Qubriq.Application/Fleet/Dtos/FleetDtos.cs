using Qubriq.Domain.Entities.Fleet;

namespace Qubriq.Application.Fleet.Dtos;

public record CreateVehicleRequest(
    string RegistrationNumber,
    string VehicleType,
    double CapacityKg,
    double CargoLengthCm,
    double CargoWidthCm,
    double CargoHeightCm);

public record UpdateVehicleRequest(
    string VehicleType,
    double CapacityKg,
    double CargoLengthCm,
    double CargoWidthCm,
    double CargoHeightCm,
    VehicleStatus Status);

public record VehicleDto(
    Guid Id,
    string RegistrationNumber,
    string VehicleType,
    double CapacityKg,
    double CargoLengthCm,
    double CargoWidthCm,
    double CargoHeightCm,
    double CargoVolumeCm3,
    string Status,
    Guid? DriverId,
    string? DriverName,
    double UsedWeightKg,
    double UsedVolumeCm3,
    double WeightUtilizationPct,
    double VolumeUtilizationPct);

public record CreateDriverRequest(string FullName, string LicenseNumber, string Phone);
public record DriverDto(Guid Id, string FullName, string LicenseNumber, string Phone, bool IsAvailable);
public record AssignDriverRequest(Guid DriverId);
public record AllocateShipmentsRequest(IReadOnlyList<Guid> ShipmentIds);

public record AllocatedShipmentResult(Guid ShipmentId, string TrackingCode, Guid VehicleId, string RegistrationNumber);
public record UnallocatedShipmentResult(Guid ShipmentId, string TrackingCode, string Reason);
public record AllocationResponse(
    IReadOnlyList<AllocatedShipmentResult> Allocated,
    IReadOnlyList<UnallocatedShipmentResult> Unallocated);
