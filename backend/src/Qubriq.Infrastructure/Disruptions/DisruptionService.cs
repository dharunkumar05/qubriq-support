using Microsoft.EntityFrameworkCore;
using Qubriq.Application.Disruptions;
using Qubriq.Application.Disruptions.Dtos;
using Qubriq.Application.Disruptions.Interfaces;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Disruptions;
using Qubriq.Domain.Entities.Fleet;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.Infrastructure.Persistence;

namespace Qubriq.Infrastructure.Disruptions;

public class DisruptionService : IDisruptionService
{
    private readonly QubriqDbContext _db;

    public DisruptionService(QubriqDbContext db)
    {
        _db = db;
    }

    public async Task<NetworkGraphDto> GetGraphAsync(CancellationToken ct = default)
    {
        var hubs = await _db.Hubs.AsNoTracking().OrderBy(h => h.Code).ToListAsync(ct);
        var edges = await _db.NetworkEdges.AsNoTracking().ToListAsync(ct);
        return new NetworkGraphDto(
            hubs.Select(h => new HubDto(h.Id, h.Code, h.Name, h.Latitude, h.Longitude, h.IsOperational)).ToList(),
            edges.Select(e => new EdgeDto(e.Id, e.FromHubId, e.ToHubId, e.DistanceKm, e.EstimatedMinutes, e.IsBlocked)).ToList());
    }

    public async Task<HubDto> CreateHubAsync(CreateHubRequest request, CancellationToken ct = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.Hubs.AnyAsync(h => h.Code == code, ct))
            throw new DomainException($"Hub '{code}' already exists.", 409);

        var hub = new Hub
        {
            Code = code,
            Name = request.Name.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            IsOperational = true
        };
        _db.Hubs.Add(hub);
        await _db.SaveChangesAsync(ct);
        return new HubDto(hub.Id, hub.Code, hub.Name, hub.Latitude, hub.Longitude, hub.IsOperational);
    }

    public async Task<EdgeDto> CreateEdgeAsync(CreateEdgeRequest request, CancellationToken ct = default)
    {
        if (request.FromHubId == request.ToHubId)
            throw new DomainException("Edge endpoints must be distinct hubs.", 400);

        var edge = new NetworkEdge
        {
            FromHubId = request.FromHubId,
            ToHubId = request.ToHubId,
            DistanceKm = request.DistanceKm,
            EstimatedMinutes = request.EstimatedMinutes,
            IsBlocked = false
        };
        _db.NetworkEdges.Add(edge);
        await _db.SaveChangesAsync(ct);
        return new EdgeDto(edge.Id, edge.FromHubId, edge.ToHubId, edge.DistanceKm, edge.EstimatedMinutes, edge.IsBlocked);
    }

    public async Task<DisruptionAnalysisResponse> AnalyzeAsync(AnalyzeDisruptionRequest request, CancellationToken ct = default)
    {
        var hubs = await _db.Hubs.ToListAsync(ct);
        var edges = await _db.NetworkEdges.ToListAsync(ct);
        var activeShipments = await _db.Shipments.Include(s => s.CargoItems)
            .Where(s => s.Status != ShipmentStatus.Delivered && s.Status != ShipmentStatus.Cancelled)
            .ToListAsync(ct);

        var excludedHubs = new HashSet<Guid>();
        var excludedEdges = new HashSet<Guid>();
        string targetLabel;
        List<Shipment> affected;

        if (request.DisruptionType == "VehicleBreakdown")
        {
            var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == request.TargetId, ct)
                          ?? throw new DomainException("Vehicle not found.", 404);
            targetLabel = vehicle.RegistrationNumber;
            affected = activeShipments.Where(s => s.AssignedVehicleId == vehicle.Id).ToList();
        }
        else if (request.DisruptionType == "HubFailure")
        {
            var hub = hubs.FirstOrDefault(h => h.Id == request.TargetId)
                      ?? throw new DomainException("Hub not found.", 404);
            targetLabel = $"{hub.Code} ({hub.Name})";
            excludedHubs.Add(hub.Id);
            affected = activeShipments.Where(s =>
                s.PickupLocation.Contains(hub.Name, StringComparison.OrdinalIgnoreCase) ||
                s.DropLocation.Contains(hub.Name, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        else if (request.DisruptionType == "RouteBlocked")
        {
            var edge = edges.FirstOrDefault(e => e.Id == request.TargetId)
                       ?? throw new DomainException("Network edge not found.", 404);
            var fromName = hubs.FirstOrDefault(h => h.Id == edge.FromHubId)?.Name ?? edge.FromHubId.ToString();
            var toName = hubs.FirstOrDefault(h => h.Id == edge.ToHubId)?.Name ?? edge.ToHubId.ToString();
            targetLabel = $"{fromName} <-> {toName}";
            excludedEdges.Add(edge.Id);
            affected = activeShipments.Where(s =>
                (s.PickupLocation.Contains(fromName, StringComparison.OrdinalIgnoreCase) &&
                 s.DropLocation.Contains(toName, StringComparison.OrdinalIgnoreCase)) ||
                (s.PickupLocation.Contains(toName, StringComparison.OrdinalIgnoreCase) &&
                 s.DropLocation.Contains(fromName, StringComparison.OrdinalIgnoreCase))).ToList();
        }
        else
        {
            throw new DomainException("DisruptionType must be HubFailure, RouteBlocked, or VehicleBreakdown.", 400);
        }

        var availableVehicle = await _db.Vehicles.AsNoTracking()
            .Where(v => v.Status == VehicleStatus.Available && v.Id != request.TargetId)
            .OrderByDescending(v => v.CapacityKg)
            .FirstOrDefaultAsync(ct);

        var ewayShipmentIds = (await _db.EWayBills.AsNoTracking().Select(e => e.ShipmentId).ToListAsync(ct)).ToHashSet();

        var graphNodes = hubs.Select(h => new GraphNode(h.Id, h.Code, h.Name, h.IsOperational)).ToList();
        var graphEdges = edges.Select(e => new GraphEdge(e.Id, e.FromHubId, e.ToHubId, e.DistanceKm, e.EstimatedMinutes, e.IsBlocked)).ToList();

        var recoveryList = new List<AffectedShipmentRecoveryDto>();
        foreach (var s in affected)
        {
            var startHub = hubs.FirstOrDefault(h => s.PickupLocation.Contains(h.Name, StringComparison.OrdinalIgnoreCase));
            var endHub = hubs.FirstOrDefault(h => s.DropLocation.Contains(h.Name, StringComparison.OrdinalIgnoreCase));

            ShortestPathResult altPath = new(false, [], 0, 0);
            if (startHub != null && endHub != null)
            {
                altPath = NetworkGraphAnalyzer.FindShortestPath(
                    graphNodes, graphEdges, startHub.Id, endHub.Id, excludedHubs, excludedEdges);
            }

            var hasEwb = ewayShipmentIds.Contains(s.Id);
            var action = request.DisruptionType == "VehicleBreakdown"
                ? (availableVehicle != null ? $"Reassign to {availableVehicle.RegistrationNumber}" : "No spare vehicle available; hold & notify")
                : (altPath.Found ? $"Reroute via {string.Join(" -> ", altPath.HubPath)}" : "No alternative graph path; manual dispatch required");

            if (hasEwb) action += " + Check/Extend E-Way Bill";

            recoveryList.Add(new AffectedShipmentRecoveryDto(
                s.Id,
                s.TrackingCode,
                action,
                altPath.HubPath,
                altPath.Found ? altPath.TotalDistanceKm : null,
                request.DisruptionType == "VehicleBreakdown" ? availableVehicle?.RegistrationNumber : null,
                hasEwb));
        }

        var summary = $"{affected.Count} active shipment(s) impacted by {request.DisruptionType} on {targetLabel}.";
        var evt = new DisruptionEvent
        {
            DisruptionType = request.DisruptionType,
            TargetId = request.TargetId,
            TargetLabel = targetLabel,
            AffectedShipmentCount = affected.Count,
            RecoverySummary = summary
        };
        _db.DisruptionEvents.Add(evt);
        await _db.SaveChangesAsync(ct);

        return new DisruptionAnalysisResponse(
            evt.Id, evt.DisruptionType, evt.TargetLabel, evt.AffectedShipmentCount,
            evt.RecoverySummary, recoveryList, evt.OccurredAtUtc);
    }

    public async Task<IReadOnlyList<DisruptionAnalysisResponse>> ListEventsAsync(CancellationToken ct = default)
    {
        var events = await _db.DisruptionEvents.AsNoTracking()
            .OrderByDescending(e => e.OccurredAtUtc)
            .Take(25)
            .ToListAsync(ct);

        return events.Select(e => new DisruptionAnalysisResponse(
            e.Id, e.DisruptionType, e.TargetLabel, e.AffectedShipmentCount,
            e.RecoverySummary, [], e.OccurredAtUtc)).ToList();
    }
}
