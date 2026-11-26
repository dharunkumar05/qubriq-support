using Qubriq.Application.LoadPlanning.Dtos;

namespace Qubriq.Application.LoadPlanning.Interfaces;

public interface ILoadPlanningService
{
    Task<LoadPlanDto> OptimizeAsync(OptimizeLoadPlanRequest request, CancellationToken ct = default);
    Task<LoadPlanDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<LoadPlanDto?> GetLatestForVehicleAsync(Guid vehicleId, CancellationToken ct = default);
}
