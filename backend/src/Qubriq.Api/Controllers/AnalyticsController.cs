using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Fleet;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.Infrastructure.Persistence;

namespace Qubriq.Api.Controllers;

[ApiController]
[Route("api/analytics")]
[Authorize]
public class AnalyticsController : ControllerBase
{
    private readonly QubriqDbContext _db;

    public AnalyticsController(QubriqDbContext db)
    {
        _db = db;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<object>> GetDashboard(CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var email = (User.FindFirstValue(ClaimTypes.Email) ?? string.Empty).Trim().ToLowerInvariant();

        IQueryable<Shipment> shipmentQuery = _db.Shipments.AsNoTracking();
        if (role == AppRoles.BookingCustomer)
            shipmentQuery = shipmentQuery.Where(s => s.CustomerUserId == userId);
        else if (role == AppRoles.ShipmentRecipient)
            shipmentQuery = shipmentQuery.Where(s => s.RecipientEmail == email);

        var shipments = await shipmentQuery.ToListAsync(ct);
        int totalShipments = shipments.Count;
        int activeShipments = shipments.Count(s => s.Status is not ShipmentStatus.Delivered and not ShipmentStatus.Cancelled);
        int delivered = shipments.Count(s => s.Status == ShipmentStatus.Delivered);
        int onTimeDelivered = shipments.Count(s => s.Status == ShipmentStatus.Delivered && (s.UpdatedAtUtc ?? s.CreatedAtUtc) <= s.DeliveryDeadlineUtc);
        double onTimeRatePct = delivered > 0 ? Math.Round((double)onTimeDelivered / delivered * 100, 1) : 0;

        bool isOps = role is AppRoles.Admin or AppRoles.Dispatcher;
        int totalVehicles = isOps ? await _db.Vehicles.CountAsync(ct) : 0;
        int availableVehicles = isOps ? await _db.Vehicles.CountAsync(v => v.Status == VehicleStatus.Available, ct) : 0;
        int openComplianceAlerts = isOps
            ? await _db.ComplianceAlerts.CountAsync(a => !a.IsResolved, ct)
            : await _db.ComplianceAlerts.CountAsync(a => !a.IsResolved && shipments.Select(s => s.Id).Contains(a.ShipmentId), ct);
        int disruptionCount = isOps ? await _db.DisruptionEvents.CountAsync(ct) : 0;
        int mlModelCount = isOps ? await _db.MlModelVersions.CountAsync(ct) : 0;

        double avgUtil = 0;
        if (isOps && totalVehicles > 0)
        {
            var latestPlans = await _db.LoadPlans.AsNoTracking().OrderByDescending(lp => lp.CreatedAtUtc).Take(20).ToListAsync(ct);
            if (latestPlans.Count > 0) avgUtil = Math.Round(latestPlans.Average(p => p.WeightUtilizationPct), 1);
        }

        return Ok(new
        {
            role,
            totalShipments,
            activeShipments,
            deliveredShipments = delivered,
            onTimeRatePct,
            totalVehicles,
            availableVehicles,
            avgWeightUtilizationPct = avgUtil,
            openComplianceAlerts,
            disruptionCount,
            mlModelCount
        });
    }
}
