using Qubriq.Application.Shipments.Dtos;

namespace Qubriq.Application.Shipments.Interfaces;

public interface IShipmentService
{
    Task<IReadOnlyList<ShipmentDto>> ListAsync(Guid userId, string role, string email, CancellationToken ct = default);
    Task<ShipmentDto> GetByIdAsync(Guid id, Guid userId, string role, string email, CancellationToken ct = default);
    Task<ShipmentDto> CreateAsync(Guid customerUserId, CreateShipmentRequest request, CancellationToken ct = default);
    Task<ShipmentDto> UpdateAsync(Guid id, Guid userId, string role, UpdateShipmentRequest request, CancellationToken ct = default);
    Task<ShipmentDto> CancelAsync(Guid id, Guid userId, string role, CancellationToken ct = default);
}
