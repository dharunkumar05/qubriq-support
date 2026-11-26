namespace Qubriq.Application.Disruptions.Dtos;

public record CreateHubRequest(string Code, string Name, double Latitude, double Longitude);
public record HubDto(Guid Id, string Code, string Name, double Latitude, double Longitude, bool IsOperational);

public record CreateEdgeRequest(Guid FromHubId, Guid ToHubId, double DistanceKm, double EstimatedMinutes);
public record EdgeDto(Guid Id, Guid FromHubId, Guid ToHubId, double DistanceKm, double EstimatedMinutes, bool IsBlocked);

public record NetworkGraphDto(IReadOnlyList<HubDto> Hubs, IReadOnlyList<EdgeDto> Edges);

public record AnalyzeDisruptionRequest(string DisruptionType, Guid TargetId);

public record AffectedShipmentRecoveryDto(
    Guid ShipmentId,
    string TrackingCode,
    string RecommendedAction,
    IReadOnlyList<string> AlternativeRouteHubs,
    double? AlternativeDistanceKm,
    string? SuggestedReassignVehicleReg,
    bool HasEWayBillRisk);

public record DisruptionAnalysisResponse(
    Guid DisruptionEventId,
    string DisruptionType,
    string TargetLabel,
    int AffectedCount,
    string RecoverySummary,
    IReadOnlyList<AffectedShipmentRecoveryDto> AffectedShipments,
    DateTime OccurredAtUtc);
