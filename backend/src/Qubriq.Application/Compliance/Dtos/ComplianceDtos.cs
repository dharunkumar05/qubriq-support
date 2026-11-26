namespace Qubriq.Application.Compliance.Dtos;

public record CreateEWayBillRequest(
    string BillNumber,
    Guid ShipmentId,
    Guid? VehicleId,
    DateTime ValidFromUtc,
    DateTime ValidUntilUtc);

public record ExtendEWayBillRequest(DateTime NewValidUntilUtc, string Reason);

public record EWayBillDto(
    Guid Id,
    string BillNumber,
    Guid ShipmentId,
    Guid? VehicleId,
    DateTime ValidFromUtc,
    DateTime ValidUntilUtc,
    string Status,
    int ExtensionCount,
    string? LastExtensionReason,
    DateTime CreatedAtUtc);

public record ComplianceAlertDto(
    Guid Id,
    Guid EWayBillId,
    Guid ShipmentId,
    string Severity,
    string Message,
    bool IsResolved,
    DateTime CreatedAtUtc);
