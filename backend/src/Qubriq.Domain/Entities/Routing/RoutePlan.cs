using Qubriq.Domain.Common;

namespace Qubriq.Domain.Entities.Routing;

public class RoutePlan : BaseEntity
{
    public Guid VehicleId { get; set; }
    public double TotalDistanceKm { get; set; }
    public double EstimatedDurationMinutes { get; set; }
    public DateTime EstimatedArrivalUtc { get; set; }
    public string ProviderName { get; set; } = string.Empty;

    public ICollection<RouteStop> Stops { get; set; } = new List<RouteStop>();
}

public class RouteStop : BaseEntity
{
    public Guid RoutePlanId { get; set; }
    public RoutePlan RoutePlan { get; set; } = null!;
    public Guid ShipmentId { get; set; }
    public int SequenceOrder { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string StopType { get; set; } = "Drop";
    public DateTime EstimatedArrivalUtc { get; set; }
    public DateTime DeadlineUtc { get; set; }
    public bool IsDeadlineMet { get; set; }
}
