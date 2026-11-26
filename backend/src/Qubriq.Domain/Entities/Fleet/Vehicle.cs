using Qubriq.Domain.Common;

namespace Qubriq.Domain.Entities.Fleet;

public enum VehicleStatus
{
    Available,
    Assigned,
    InTransit,
    Maintenance
}

public class Driver : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsAvailable { get; set; } = true;
}

public class Vehicle : BaseEntity
{
    public string RegistrationNumber { get; set; } = string.Empty;
    public string VehicleType { get; set; } = string.Empty;
    public double CapacityKg { get; set; }
    public double CargoLengthCm { get; set; }
    public double CargoWidthCm { get; set; }
    public double CargoHeightCm { get; set; }
    public VehicleStatus Status { get; set; } = VehicleStatus.Available;

    public Guid? DriverId { get; set; }
    public Driver? Driver { get; set; }

    public double CargoVolumeCm3 => CargoLengthCm * CargoWidthCm * CargoHeightCm;
}
