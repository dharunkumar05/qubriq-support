using Qubriq.Application.Compliance.Dtos;

namespace Qubriq.Application.Compliance.Interfaces;

public interface IEWayBillService
{
    Task<IReadOnlyList<EWayBillDto>> ListAsync(Guid userId, string role, CancellationToken ct = default);
    Task<EWayBillDto> CreateAsync(CreateEWayBillRequest request, CancellationToken ct = default);
    Task<EWayBillDto> ExtendAsync(Guid id, ExtendEWayBillRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ComplianceAlertDto>> ListAlertsAsync(CancellationToken ct = default);
    Task<int> EvaluateActiveBillsAsync(CancellationToken ct = default);
}
