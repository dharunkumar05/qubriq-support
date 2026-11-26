using Qubriq.Application.Fleet.Dtos;

namespace Qubriq.Application.Fleet.Interfaces;

public interface IFleetService
{
    Task<IReadOnlyList<VehicleDto>> ListVehiclesAsync(CancellationToken ct = default);
    Task<VehicleDto> CreateVehicleAsync(CreateVehicleRequest request, CancellationToken ct = default);
    Task<VehicleDto> UpdateVehicleAsync(Guid id, UpdateVehicleRequest request, CancellationToken ct = default);
    Task DeleteVehicleAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<DriverDto>> ListDriversAsync(CancellationToken ct = default);
    Task<DriverDto> CreateDriverAsync(CreateDriverRequest request, CancellationToken ct = default);
    Task<VehicleDto> AssignDriverAsync(Guid vehicleId, AssignDriverRequest request, CancellationToken ct = default);

    Task<AllocationResponse> AllocateShipmentsAsync(AllocateShipmentsRequest request, CancellationToken ct = default);
}
