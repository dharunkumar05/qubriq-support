using Qubriq.Domain.Common;

namespace Qubriq.Domain.Entities.Shipments;

public enum ShipmentStatus
{
    Booked,
    Planned,
    Loaded,
    InTransit,
    Delivered,
    Exception,
    Cancelled
}

public enum ShipmentPriority
{
    Standard,
    Express,
    Critical
}

public class Shipment : BaseEntity
{
    public string TrackingCode { get; set; } = string.Empty;
    public Guid CustomerUserId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientEmail { get; set; } = string.Empty;
    public string PickupLocation { get; set; } = string.Empty;
    public string DropLocation { get; set; } = string.Empty;
    public double PickupLatitude { get; set; }
    public double PickupLongitude { get; set; }
    public double DropLatitude { get; set; }
    public double DropLongitude { get; set; }
    public ShipmentPriority Priority { get; set; } = ShipmentPriority.Standard;
    public ShipmentStatus Status { get; set; } = ShipmentStatus.Booked;
    public DateTime DeliveryDeadlineUtc { get; set; }
    public Guid? AssignedVehicleId { get; set; }

    public ICollection<CargoItem> CargoItems { get; set; } = new List<CargoItem>();

    public double TotalWeightKg => CargoItems.Sum(c => c.WeightKg * c.Quantity);
    public double TotalVolumeCm3 => CargoItems.Sum(c => c.LengthCm * c.WidthCm * c.HeightCm * c.Quantity);
}

public class CargoItem : BaseEntity
{
    public Guid ShipmentId { get; set; }
    public Shipment Shipment { get; set; } = null!;
    public string Description { get; set; } = string.Empty;
    public double WeightKg { get; set; }
    public double LengthCm { get; set; }
    public double WidthCm { get; set; }
    public double HeightCm { get; set; }
    public int Quantity { get; set; } = 1;
    public bool IsFragile { get; set; }
    public bool IsStackable { get; set; } = true;
}
