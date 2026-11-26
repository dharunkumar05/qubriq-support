using Qubriq.Domain.Common;

namespace Qubriq.Domain.Entities.Compliance;

public enum EWayBillStatus
{
    Valid,
    AtRisk,
    Expired
}

public class EWayBill : BaseEntity
{
    public string BillNumber { get; set; } = string.Empty;
    public Guid ShipmentId { get; set; }
    public Guid? VehicleId { get; set; }
    public DateTime ValidFromUtc { get; set; }
    public DateTime ValidUntilUtc { get; set; }
    public EWayBillStatus Status { get; set; } = EWayBillStatus.Valid;
    public int ExtensionCount { get; set; }
    public string? LastExtensionReason { get; set; }

    public ICollection<ComplianceAlert> Alerts { get; set; } = new List<ComplianceAlert>();
}

public class ComplianceAlert : BaseEntity
{
    public Guid EWayBillId { get; set; }
    public EWayBill EWayBill { get; set; } = null!;
    public Guid ShipmentId { get; set; }
    public string Severity { get; set; } = "AtRisk";
    public string Message { get; set; } = string.Empty;
    public bool IsResolved { get; set; }
}
