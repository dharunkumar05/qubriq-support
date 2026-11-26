using Qubriq.Domain.Common;

namespace Qubriq.Domain.Entities.Disruptions;

public class Hub : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public bool IsOperational { get; set; } = true;
}

public class NetworkEdge : BaseEntity
{
    public Guid FromHubId { get; set; }
    public Guid ToHubId { get; set; }
    public double DistanceKm { get; set; }
    public double EstimatedMinutes { get; set; }
    public bool IsBlocked { get; set; }
}

public class DisruptionEvent : BaseEntity
{
    public string DisruptionType { get; set; } = string.Empty; // HubFailure | RouteBlocked | VehicleBreakdown
    public Guid TargetId { get; set; }
    public string TargetLabel { get; set; } = string.Empty;
    public int AffectedShipmentCount { get; set; }
    public string RecoverySummary { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
