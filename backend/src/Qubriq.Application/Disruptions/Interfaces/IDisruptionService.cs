using Qubriq.Application.Disruptions.Dtos;

namespace Qubriq.Application.Disruptions.Interfaces;

public interface IDisruptionService
{
    Task<NetworkGraphDto> GetGraphAsync(CancellationToken ct = default);
    Task<HubDto> CreateHubAsync(CreateHubRequest request, CancellationToken ct = default);
    Task<EdgeDto> CreateEdgeAsync(CreateEdgeRequest request, CancellationToken ct = default);
    Task<DisruptionAnalysisResponse> AnalyzeAsync(AnalyzeDisruptionRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<DisruptionAnalysisResponse>> ListEventsAsync(CancellationToken ct = default);
}
