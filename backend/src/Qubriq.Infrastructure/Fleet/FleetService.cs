using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Qubriq.Application.Fleet.Dtos;
using Qubriq.Application.Fleet.Interfaces;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Fleet;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.Infrastructure.Persistence;

namespace Qubriq.Infrastructure.Fleet;

public class FleetService : IFleetService
{
    private readonly QubriqDbContext _db;
    private readonly IValidator<CreateVehicleRequest> _vehicleValidator;
    private readonly IValidator<CreateDriverRequest> _driverValidator;
    private readonly IValidator<AllocateShipmentsRequest> _allocateValidator;

    public FleetService(
        QubriqDbContext db,
        IValidator<CreateVehicleRequest> vehicleValidator,
        IValidator<CreateDriverRequest> driverValidator,
        IValidator<AllocateShipmentsRequest> allocateValidator)
    {
        _db = db;
        _vehicleValidator = vehicleValidator;
        _driverValidator = driverValidator;
        _allocateValidator = allocateValidator;
    }

    public async Task<IReadOnlyList<VehicleDto>> ListVehiclesAsync(CancellationToken ct = default)
    {
        var vehicles = await _db.Vehicles.Include(v => v.Driver).AsNoTracking()
            .OrderBy(v => v.RegistrationNumber).ToListAsync(ct);

        var activeShipments = await _db.Shipments.Include(s => s.CargoItems)
            .Where(s => s.AssignedVehicleId != null &&
                        s.Status != ShipmentStatus.Delivered &&
                        s.Status != ShipmentStatus.Cancelled)
            .AsNoTracking()
            .ToListAsync(ct);

        var grouped = activeShipments
            .GroupBy(s => s.AssignedVehicleId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        return vehicles.Select(v =>
        {
            var assigned = grouped.TryGetValue(v.Id, out var list) ? list : [];
            return ToVehicleDto(v, assigned);
        }).ToList();
    }

    public async Task<VehicleDto> CreateVehicleAsync(CreateVehicleRequest request, CancellationToken ct = default)
    {
        await _vehicleValidator.ValidateAndThrowAsync(request, ct);
        var reg = request.RegistrationNumber.Trim().ToUpperInvariant();
        if (await _db.Vehicles.AnyAsync(v => v.RegistrationNumber == reg, ct))
        {
            throw new DomainException($"Vehicle '{reg}' already exists.", 409);
        }

        var vehicle = new Vehicle
        {
            RegistrationNumber = reg,
            VehicleType = request.VehicleType.Trim(),
            CapacityKg = request.CapacityKg,
            CargoLengthCm = request.CargoLengthCm,
            CargoWidthCm = request.CargoWidthCm,
            CargoHeightCm = request.CargoHeightCm,
            Status = VehicleStatus.Available
        };
        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync(ct);
        return ToVehicleDto(vehicle, []);
    }

    public async Task<VehicleDto> UpdateVehicleAsync(Guid id, UpdateVehicleRequest request, CancellationToken ct = default)
    {
        var vehicle = await _db.Vehicles.Include(v => v.Driver).FirstOrDefaultAsync(v => v.Id == id, ct)
                      ?? throw new DomainException("Vehicle not found.", 404);

        vehicle.VehicleType = request.VehicleType.Trim();
        vehicle.CapacityKg = request.CapacityKg;
        vehicle.CargoLengthCm = request.CargoLengthCm;
        vehicle.CargoWidthCm = request.CargoWidthCm;
        vehicle.CargoHeightCm = request.CargoHeightCm;
        vehicle.Status = request.Status;
        vehicle.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return ToVehicleDto(vehicle, []);
    }

    public async Task DeleteVehicleAsync(Guid id, CancellationToken ct = default)
    {
        var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == id, ct)
                      ?? throw new DomainException("Vehicle not found.", 404);

        var hasActiveShipments = await _db.Shipments.AnyAsync(
            s => s.AssignedVehicleId == id && s.Status != ShipmentStatus.Delivered && s.Status != ShipmentStatus.Cancelled, ct);
        if (hasActiveShipments)
        {
            throw new DomainException("Cannot delete a vehicle with active assigned shipments.", 409);
        }

        _db.Vehicles.Remove(vehicle);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<DriverDto>> ListDriversAsync(CancellationToken ct = default)
    {
        var drivers = await _db.Drivers.AsNoTracking().OrderBy(d => d.FullName).ToListAsync(ct);
        return drivers.Select(d => new DriverDto(d.Id, d.FullName, d.LicenseNumber, d.Phone, d.IsAvailable)).ToList();
    }

    public async Task<DriverDto> CreateDriverAsync(CreateDriverRequest request, CancellationToken ct = default)
    {
        await _driverValidator.ValidateAndThrowAsync(request, ct);
        var license = request.LicenseNumber.Trim().ToUpperInvariant();
        if (await _db.Drivers.AnyAsync(d => d.LicenseNumber == license, ct))
        {
            throw new DomainException($"Driver with license '{license}' already exists.", 409);
        }

        var driver = new Driver
        {
            FullName = request.FullName.Trim(),
            LicenseNumber = license,
            Phone = request.Phone.Trim(),
            IsAvailable = true
        };
        _db.Drivers.Add(driver);
        await _db.SaveChangesAsync(ct);
        return new DriverDto(driver.Id, driver.FullName, driver.LicenseNumber, driver.Phone, driver.IsAvailable);
    }

    public async Task<VehicleDto> AssignDriverAsync(Guid vehicleId, AssignDriverRequest request, CancellationToken ct = default)
    {
        var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId, ct)
                      ?? throw new DomainException("Vehicle not found.", 404);
        var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.Id == request.DriverId, ct)
                     ?? throw new DomainException("Driver not found.", 404);

        vehicle.DriverId = driver.Id;
        vehicle.Driver = driver;
        vehicle.UpdatedAtUtc = DateTime.UtcNow;
        driver.IsAvailable = false;
        await _db.SaveChangesAsync(ct);
        return ToVehicleDto(vehicle, []);
    }

    public async Task<AllocationResponse> AllocateShipmentsAsync(AllocateShipmentsRequest request, CancellationToken ct = default)
    {
        await _allocateValidator.ValidateAndThrowAsync(request, ct);

        var shipments = await _db.Shipments.Include(s => s.CargoItems)
            .Where(s => request.ShipmentIds.Contains(s.Id))
            .ToListAsync(ct);

        var vehicles = await _db.Vehicles
            .Where(v => v.Status == VehicleStatus.Available || v.Status == VehicleStatus.Assigned)
            .ToListAsync(ct);

        var existingAssigned = await _db.Shipments.Include(s => s.CargoItems)
            .Where(s => s.AssignedVehicleId != null &&
                        s.Status != ShipmentStatus.Delivered &&
                        s.Status != ShipmentStatus.Cancelled)
            .ToListAsync(ct);

        var vehicleLoad = vehicles.ToDictionary(
            v => v.Id,
            v =>
            {
                var current = existingAssigned.Where(s => s.AssignedVehicleId == v.Id).ToList();
                return (
                    RemainingKg: v.CapacityKg - current.Sum(s => s.TotalWeightKg),
                    RemainingVol: v.CargoVolumeCm3 - current.Sum(s => s.TotalVolumeCm3)
                );
            });

        var allocated = new List<AllocatedShipmentResult>();
        var unallocated = new List<UnallocatedShipmentResult>();

        var orderedShipments = shipments
            .OrderByDescending(s => s.Priority)
            .ThenBy(s => s.DeliveryDeadlineUtc);

        foreach (var s in orderedShipments)
        {
            if (s.Status != ShipmentStatus.Booked)
            {
                unallocated.Add(new UnallocatedShipmentResult(s.Id, s.TrackingCode, $"Shipment is in '{s.Status}' status."));
                continue;
            }

            var reqKg = s.TotalWeightKg;
            var reqVol = s.TotalVolumeCm3;

            // Best-fit: choose eligible vehicle with smallest remaining capacity that still fits both weight & volume
            var bestVehicle = vehicles
                .Where(v => vehicleLoad[v.Id].RemainingKg >= reqKg && vehicleLoad[v.Id].RemainingVol >= reqVol)
                .OrderBy(v => vehicleLoad[v.Id].RemainingKg - reqKg)
                .ThenBy(v => vehicleLoad[v.Id].RemainingVol - reqVol)
                .FirstOrDefault();

            if (bestVehicle == null)
            {
                unallocated.Add(new UnallocatedShipmentResult(s.Id, s.TrackingCode, "No available vehicle has sufficient remaining weight and volume."));
                continue;
            }

            s.AssignedVehicleId = bestVehicle.Id;
            s.Status = ShipmentStatus.Planned;
            s.UpdatedAtUtc = DateTime.UtcNow;
            bestVehicle.Status = VehicleStatus.Assigned;

            var load = vehicleLoad[bestVehicle.Id];
            vehicleLoad[bestVehicle.Id] = (load.RemainingKg - reqKg, load.RemainingVol - reqVol);

            allocated.Add(new AllocatedShipmentResult(s.Id, s.TrackingCode, bestVehicle.Id, bestVehicle.RegistrationNumber));
        }

        await _db.SaveChangesAsync(ct);
        return new AllocationResponse(allocated, unallocated);
    }

    private static VehicleDto ToVehicleDto(Vehicle v, IReadOnlyList<Shipment> assigned)
    {
        var usedKg = assigned.Sum(s => s.TotalWeightKg);
        var usedVol = assigned.Sum(s => s.TotalVolumeCm3);
        var weightPct = v.CapacityKg > 0 ? Math.Round(usedKg / v.CapacityKg * 100, 1) : 0;
        var volPct = v.CargoVolumeCm3 > 0 ? Math.Round(usedVol / v.CargoVolumeCm3 * 100, 1) : 0;

        return new VehicleDto(
            v.Id,
            v.RegistrationNumber,
            v.VehicleType,
            v.CapacityKg,
            v.CargoLengthCm,
            v.CargoWidthCm,
            v.CargoHeightCm,
            v.CargoVolumeCm3,
            v.Status.ToString(),
            v.DriverId,
            v.Driver?.FullName,
            usedKg,
            usedVol,
            weightPct,
            volPct);
    }
}
