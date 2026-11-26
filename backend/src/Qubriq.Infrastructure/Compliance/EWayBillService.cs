using Microsoft.EntityFrameworkCore;
using Qubriq.Application.Compliance.Dtos;
using Qubriq.Application.Compliance.Interfaces;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Compliance;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.Infrastructure.Persistence;

namespace Qubriq.Infrastructure.Compliance;

public class EWayBillService : IEWayBillService
{
    private readonly QubriqDbContext _db;

    public EWayBillService(QubriqDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<EWayBillDto>> ListAsync(Guid userId, string role, CancellationToken ct = default)
    {
        IQueryable<EWayBill> query = _db.EWayBills.AsNoTracking();
        if (role == AppRoles.BookingCustomer)
        {
            var myShipmentIds = _db.Shipments.Where(s => s.CustomerUserId == userId).Select(s => s.Id);
            query = query.Where(e => myShipmentIds.Contains(e.ShipmentId));
        }
        var list = await query.OrderByDescending(e => e.CreatedAtUtc).ToListAsync(ct);
        return list.Select(ToDto).ToList();
    }

    public async Task<EWayBillDto> CreateAsync(CreateEWayBillRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.BillNumber))
            throw new DomainException("E-Way Bill number is required.", 400);
        if (request.ValidUntilUtc <= request.ValidFromUtc)
            throw new DomainException("ValidUntilUtc must be after ValidFromUtc.", 400);

        var billNo = request.BillNumber.Trim().ToUpperInvariant();
        if (await _db.EWayBills.AnyAsync(e => e.BillNumber == billNo, ct))
            throw new DomainException($"E-Way Bill '{billNo}' already exists.", 409);

        var shipment = await _db.Shipments.FirstOrDefaultAsync(s => s.Id == request.ShipmentId, ct)
                       ?? throw new DomainException("Shipment not found.", 404);

        var bill = new EWayBill
        {
            BillNumber = billNo,
            ShipmentId = shipment.Id,
            VehicleId = request.VehicleId ?? shipment.AssignedVehicleId,
            ValidFromUtc = request.ValidFromUtc,
            ValidUntilUtc = request.ValidUntilUtc,
        };

        EvaluateSingle(bill, shipment.DeliveryDeadlineUtc, DateTime.UtcNow);
        _db.EWayBills.Add(bill);
        await _db.SaveChangesAsync(ct);
        return ToDto(bill);
    }

    public async Task<EWayBillDto> ExtendAsync(Guid id, ExtendEWayBillRequest request, CancellationToken ct = default)
    {
        var bill = await _db.EWayBills.Include(e => e.Alerts).FirstOrDefaultAsync(e => e.Id == id, ct)
                   ?? throw new DomainException("E-Way Bill not found.", 404);

        if (request.NewValidUntilUtc <= bill.ValidUntilUtc)
            throw new DomainException("New validity must be later than current validity.", 400);

        bill.ValidUntilUtc = request.NewValidUntilUtc;
        bill.ExtensionCount++;
        bill.LastExtensionReason = request.Reason;
        bill.UpdatedAtUtc = DateTime.UtcNow;

        foreach (var alert in bill.Alerts.Where(a => !a.IsResolved))
        {
            alert.IsResolved = true;
        }

        var shipment = await _db.Shipments.AsNoTracking().FirstAsync(s => s.Id == bill.ShipmentId, ct);
        EvaluateSingle(bill, shipment.DeliveryDeadlineUtc, DateTime.UtcNow);

        await _db.SaveChangesAsync(ct);
        return ToDto(bill);
    }

    public async Task<IReadOnlyList<ComplianceAlertDto>> ListAlertsAsync(CancellationToken ct = default)
    {
        var alerts = await _db.ComplianceAlerts.AsNoTracking()
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(ct);
        return alerts.Select(a => new ComplianceAlertDto(
            a.Id, a.EWayBillId, a.ShipmentId, a.Severity, a.Message, a.IsResolved, a.CreatedAtUtc)).ToList();
    }

    public async Task<int> EvaluateActiveBillsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var bills = await _db.EWayBills.Include(e => e.Alerts).ToListAsync(ct);
        var shipments = await _db.Shipments.AsNoTracking()
            .Where(s => s.Status != ShipmentStatus.Delivered && s.Status != ShipmentStatus.Cancelled)
            .ToDictionaryAsync(s => s.Id, ct);

        int alertsRaised = 0;
        foreach (var bill in bills)
        {
            if (!shipments.TryGetValue(bill.ShipmentId, out var shipment)) continue;
            var latestStopEta = await _db.RouteStops.AsNoTracking()
                .Where(rs => rs.ShipmentId == shipment.Id && rs.StopType == "Drop")
                .OrderByDescending(rs => rs.CreatedAtUtc)
                .Select(rs => (DateTime?)rs.EstimatedArrivalUtc)
                .FirstOrDefaultAsync(ct);

            var predictedDelivery = latestStopEta ?? shipment.DeliveryDeadlineUtc;
            if (EvaluateSingle(bill, predictedDelivery, now))
            {
                alertsRaised++;
            }
        }

        await _db.SaveChangesAsync(ct);
        return alertsRaised;
    }

    private static bool EvaluateSingle(EWayBill bill, DateTime predictedDeliveryUtc, DateTime nowUtc)
    {
        if (nowUtc >= bill.ValidUntilUtc)
        {
            bill.Status = EWayBillStatus.Expired;
            return EnsureAlert(bill, "Expired", $"E-Way Bill {bill.BillNumber} expired at {bill.ValidUntilUtc:u}.");
        }

        if (predictedDeliveryUtc > bill.ValidUntilUtc || bill.ValidUntilUtc - nowUtc <= TimeSpan.FromHours(4))
        {
            bill.Status = EWayBillStatus.AtRisk;
            return EnsureAlert(bill, "AtRisk",
                $"E-Way Bill {bill.BillNumber} expires at {bill.ValidUntilUtc:u} before predicted delivery {predictedDeliveryUtc:u}.");
        }

        bill.Status = EWayBillStatus.Valid;
        return false;
    }

    private static bool EnsureAlert(EWayBill bill, string severity, string message)
    {
        if (bill.Alerts.Any(a => !a.IsResolved && a.Severity == severity))
            return false;

        bill.Alerts.Add(new ComplianceAlert
        {
            EWayBill = bill,
            ShipmentId = bill.ShipmentId,
            Severity = severity,
            Message = message,
            IsResolved = false
        });
        return true;
    }

    private static EWayBillDto ToDto(EWayBill e) => new(
        e.Id, e.BillNumber, e.ShipmentId, e.VehicleId, e.ValidFromUtc, e.ValidUntilUtc,
        e.Status.ToString(), e.ExtensionCount, e.LastExtensionReason, e.CreatedAtUtc);
}
