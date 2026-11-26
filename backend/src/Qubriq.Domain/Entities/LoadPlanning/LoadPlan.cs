using Qubriq.Domain.Common;

namespace Qubriq.Domain.Entities.LoadPlanning;

public class LoadPlan : BaseEntity
{
    public Guid VehicleId { get; set; }
    public double TotalWeightKg { get; set; }
    public double WeightUtilizationPct { get; set; }
    public double VolumeUtilizationPct { get; set; }
    public double CenterOfGravityXCm { get; set; }
    public double CenterOfGravityYCm { get; set; }
    public double CenterOfGravityZCm { get; set; }

    public ICollection<LoadPlacement> Placements { get; set; } = new List<LoadPlacement>();
    public ICollection<UnplacedLoadItem> UnplacedItems { get; set; } = new List<UnplacedLoadItem>();
}

public class LoadPlacement : BaseEntity
{
    public Guid LoadPlanId { get; set; }
    public LoadPlan LoadPlan { get; set; } = null!;
    public Guid ShipmentId { get; set; }
    public Guid CargoItemId { get; set; }
    public string ItemDescription { get; set; } = string.Empty;
    public int StopSequence { get; set; }
    public double XCm { get; set; }
    public double YCm { get; set; }
    public double ZCm { get; set; }
    public double LengthCm { get; set; }
    public double WidthCm { get; set; }
    public double HeightCm { get; set; }
    public double WeightKg { get; set; }
    public string Orientation { get; set; } = "Standard";
    public bool IsFragile { get; set; }
}

public class UnplacedLoadItem : BaseEntity
{
    public Guid LoadPlanId { get; set; }
    public LoadPlan LoadPlan { get; set; } = null!;
    public Guid ShipmentId { get; set; }
    public Guid CargoItemId { get; set; }
    public string ItemDescription { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}
