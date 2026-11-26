using Microsoft.EntityFrameworkCore;
using Qubriq.Application.LoadPlanning;
using Qubriq.Application.LoadPlanning.Dtos;
using Qubriq.Application.LoadPlanning.Interfaces;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.LoadPlanning;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.Infrastructure.Persistence;

namespace Qubriq.Infrastructure.LoadPlanning;

public class LoadPlanningService : ILoadPlanningService
{
    private readonly QubriqDbContext _db;

    public LoadPlanningService(QubriqDbContext db)
    {
        _db = db;
    }

    public async Task<LoadPlanDto> OptimizeAsync(OptimizeLoadPlanRequest request, CancellationToken ct = default)
    {
        var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == request.VehicleId, ct)
                      ?? throw new DomainException("Vehicle not found.", 404);

        var shipments = await _db.Shipments.Include(s => s.CargoItems)
            .Where(s => s.AssignedVehicleId == vehicle.Id &&
                        (s.Status == ShipmentStatus.Planned || s.Status == ShipmentStatus.Loaded))
            .OrderBy(s => s.DeliveryDeadlineUtc)
            .ToListAsync(ct);

        if (shipments.Count == 0)
        {
            throw new DomainException("No planned or loaded shipments are assigned to this vehicle.", 400);
        }

        // Determine stop sequence (1 = first drop, N = last drop)
        var stopMap = new Dictionary<Guid, int>();
        if (request.StopOrderShipmentIds is { Count: > 0 })
        {
            for (int i = 0; i < request.StopOrderShipmentIds.Count; i++)
            {
                stopMap[request.StopOrderShipmentIds[i]] = i + 1;
            }
        }
        int nextStop = stopMap.Count + 1;
        foreach (var s in shipments)
        {
            if (!stopMap.ContainsKey(s.Id))
            {
                stopMap[s.Id] = nextStop++;
            }
        }

        var packableItems = new List<PackableItem>();
        foreach (var s in shipments)
        {
            int stopSeq = stopMap[s.Id];
            int priorityScore = (int)s.Priority;
            foreach (var c in s.CargoItems)
            {
                for (int q = 0; q < c.Quantity; q++)
                {
                    packableItems.Add(new PackableItem(
                        s.Id, c.Id, c.Description, stopSeq, priorityScore,
                        c.WeightKg, c.LengthCm, c.WidthCm, c.HeightCm,
                        c.IsFragile, c.IsStackable));
                }
            }
        }

        var result = BinPacker3D.Pack(
            vehicle.CargoLengthCm,
            vehicle.CargoWidthCm,
            vehicle.CargoHeightCm,
            vehicle.CapacityKg,
            packableItems);

        var plan = new LoadPlan
        {
            VehicleId = vehicle.Id,
            TotalWeightKg = result.TotalWeightKg,
            WeightUtilizationPct = vehicle.CapacityKg > 0 ? Math.Round(result.TotalWeightKg / vehicle.CapacityKg * 100, 1) : 0,
            VolumeUtilizationPct = vehicle.CargoVolumeCm3 > 0 ? Math.Round(result.TotalVolumeCm3 / vehicle.CargoVolumeCm3 * 100, 1) : 0,
            CenterOfGravityXCm = result.CogX,
            CenterOfGravityYCm = result.CogY,
            CenterOfGravityZCm = result.CogZ,
            Placements = result.Placed.Select(p => new LoadPlacement
            {
                ShipmentId = p.ShipmentId,
                CargoItemId = p.CargoItemId,
                ItemDescription = p.Description,
                StopSequence = p.StopSequence,
                XCm = p.X,
                YCm = p.Y,
                ZCm = p.Z,
                LengthCm = p.Length,
                WidthCm = p.Width,
                HeightCm = p.Height,
                WeightKg = p.WeightKg,
                Orientation = p.Orientation,
                IsFragile = p.IsFragile
            }).ToList(),
            UnplacedItems = result.Unplaced.Select(u => new UnplacedLoadItem
            {
                ShipmentId = u.ShipmentId,
                CargoItemId = u.CargoItemId,
                ItemDescription = u.Description,
                Reason = u.Reason
            }).ToList()
        };

        var placedShipmentIds = result.Placed.Select(p => p.ShipmentId).Distinct().ToHashSet();
        foreach (var s in shipments.Where(s => placedShipmentIds.Contains(s.Id)))
        {
            s.Status = ShipmentStatus.Loaded;
            s.UpdatedAtUtc = DateTime.UtcNow;
        }

        _db.LoadPlans.Add(plan);
        await _db.SaveChangesAsync(ct);

        return ToDto(plan, vehicle);
    }

    public async Task<LoadPlanDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var plan = await _db.LoadPlans
            .Include(lp => lp.Placements)
            .Include(lp => lp.UnplacedItems)
            .AsNoTracking()
            .FirstOrDefaultAsync(lp => lp.Id == id, ct)
            ?? throw new DomainException("Load plan not found.", 404);

        var vehicle = await _db.Vehicles.AsNoTracking().FirstAsync(v => v.Id == plan.VehicleId, ct);
        return ToDto(plan, vehicle);
    }

    public async Task<LoadPlanDto?> GetLatestForVehicleAsync(Guid vehicleId, CancellationToken ct = default)
    {
        var vehicle = await _db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == vehicleId, ct)
                      ?? throw new DomainException("Vehicle not found.", 404);

        var plan = await _db.LoadPlans
            .Include(lp => lp.Placements)
            .Include(lp => lp.UnplacedItems)
            .AsNoTracking()
            .Where(lp => lp.VehicleId == vehicleId)
            .OrderByDescending(lp => lp.CreatedAtUtc)
            .FirstOrDefaultAsync(ct);

        return plan == null ? null : ToDto(plan, vehicle);
    }

    private static LoadPlanDto ToDto(LoadPlan lp, Qubriq.Domain.Entities.Fleet.Vehicle v) => new(
        lp.Id,
        lp.VehicleId,
        v.RegistrationNumber,
        v.CargoLengthCm,
        v.CargoWidthCm,
        v.CargoHeightCm,
        lp.TotalWeightKg,
        lp.WeightUtilizationPct,
        lp.VolumeUtilizationPct,
        lp.CenterOfGravityXCm,
        lp.CenterOfGravityYCm,
        lp.CenterOfGravityZCm,
        lp.Placements.Select(p => new LoadPlacementDto(
            p.Id, p.ShipmentId, p.CargoItemId, p.ItemDescription, p.StopSequence,
            p.XCm, p.YCm, p.ZCm, p.LengthCm, p.WidthCm, p.HeightCm, p.WeightKg, p.Orientation, p.IsFragile)).ToList(),
        lp.UnplacedItems.Select(u => new UnplacedLoadItemDto(u.ShipmentId, u.CargoItemId, u.ItemDescription, u.Reason)).ToList(),
        lp.CreatedAtUtc);
}
