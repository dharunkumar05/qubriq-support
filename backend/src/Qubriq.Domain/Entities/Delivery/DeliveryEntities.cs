using Qubriq.Domain.Common;

namespace Qubriq.Domain.Entities.Delivery;

public class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Category { get; set; } = "Info";
    public bool IsRead { get; set; }
}

public class DeliveryConfirmation : BaseEntity
{
    public Guid ShipmentId { get; set; }
    public Guid ConfirmedByUserId { get; set; }
    public string Method { get; set; } = "OTP";
    public string ReferenceValue { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime ConfirmedAtUtc { get; set; } = DateTime.UtcNow;
}
