using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Qubriq.Application.Shipments.Dtos;
using Qubriq.Application.Shipments.Interfaces;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.Infrastructure.Persistence;

namespace Qubriq.Infrastructure.Shipments;

public class ShipmentService : IShipmentService
{
    private readonly QubriqDbContext _db;
    private readonly IValidator<CreateShipmentRequest> _createValidator;
    private readonly IValidator<UpdateShipmentRequest> _updateValidator;

    public ShipmentService(
        QubriqDbContext db,
        IValidator<CreateShipmentRequest> createValidator,
        IValidator<UpdateShipmentRequest> updateValidator)
    {
        _db = db;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IReadOnlyList<ShipmentDto>> ListAsync(Guid userId, string role, string email, CancellationToken ct = default)
    {
        IQueryable<Shipment> query = _db.Shipments.Include(s => s.CargoItems).AsNoTracking();

        if (role == AppRoles.BookingCustomer)
        {
            query = query.Where(s => s.CustomerUserId == userId);
        }
        else if (role == AppRoles.ShipmentRecipient)
        {
            var normalized = email.Trim().ToLowerInvariant();
            query = query.Where(s => s.RecipientEmail == normalized);
        }

        var list = await query.OrderByDescending(s => s.CreatedAtUtc).ToListAsync(ct);
        return list.Select(ToDto).ToList();
    }

    public async Task<ShipmentDto> GetByIdAsync(Guid id, Guid userId, string role, string email, CancellationToken ct = default)
    {
        var shipment = await _db.Shipments.Include(s => s.CargoItems)
            .FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new DomainException("Shipment not found.", 404);

        EnsureAccess(shipment, userId, role, email);
        return ToDto(shipment);
    }

    public async Task<ShipmentDto> CreateAsync(Guid customerUserId, CreateShipmentRequest request, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(request, ct);

        var shipment = new Shipment
        {
            TrackingCode = $"QBQ-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            CustomerUserId = customerUserId,
            SenderName = request.SenderName.Trim(),
            RecipientName = request.RecipientName.Trim(),
            RecipientEmail = request.RecipientEmail.Trim().ToLowerInvariant(),
            PickupLocation = request.PickupLocation.Trim(),
            DropLocation = request.DropLocation.Trim(),
            PickupLatitude = request.PickupLatitude,
            PickupLongitude = request.PickupLongitude,
            DropLatitude = request.DropLatitude,
            DropLongitude = request.DropLongitude,
            Priority = request.Priority,
            Status = ShipmentStatus.Booked,
            DeliveryDeadlineUtc = request.DeliveryDeadlineUtc,
            CargoItems = request.CargoItems.Select(c => new CargoItem
            {
                Description = c.Description.Trim(),
                WeightKg = c.WeightKg,
                LengthCm = c.LengthCm,
                WidthCm = c.WidthCm,
                HeightCm = c.HeightCm,
                Quantity = c.Quantity,
                IsFragile = c.IsFragile,
                IsStackable = c.IsStackable
            }).ToList()
        };

        _db.Shipments.Add(shipment);
        await _db.SaveChangesAsync(ct);
        return ToDto(shipment);
    }

    public async Task<ShipmentDto> UpdateAsync(Guid id, Guid userId, string role, UpdateShipmentRequest request, CancellationToken ct = default)
    {
        await _updateValidator.ValidateAndThrowAsync(request, ct);

        var shipment = await _db.Shipments.Include(s => s.CargoItems)
            .FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new DomainException("Shipment not found.", 404);

        if (role == AppRoles.BookingCustomer && shipment.CustomerUserId != userId)
        {
            throw new DomainException("You do not have permission to edit this shipment.", 403);
        }

        if (shipment.Status is not (ShipmentStatus.Booked or ShipmentStatus.Planned))
        {
            throw new DomainException($"Cannot edit shipment in '{shipment.Status}' status.", 409);
        }

        shipment.SenderName = request.SenderName.Trim();
        shipment.RecipientName = request.RecipientName.Trim();
        shipment.RecipientEmail = request.RecipientEmail.Trim().ToLowerInvariant();
        shipment.PickupLocation = request.PickupLocation.Trim();
        shipment.DropLocation = request.DropLocation.Trim();
        shipment.PickupLatitude = request.PickupLatitude;
        shipment.PickupLongitude = request.PickupLongitude;
        shipment.DropLatitude = request.DropLatitude;
        shipment.DropLongitude = request.DropLongitude;
        shipment.Priority = request.Priority;
        shipment.DeliveryDeadlineUtc = request.DeliveryDeadlineUtc;
        shipment.UpdatedAtUtc = DateTime.UtcNow;

        _db.CargoItems.RemoveRange(shipment.CargoItems);
        shipment.CargoItems = request.CargoItems.Select(c => new CargoItem
        {
            ShipmentId = shipment.Id,
            Description = c.Description.Trim(),
            WeightKg = c.WeightKg,
            LengthCm = c.LengthCm,
            WidthCm = c.WidthCm,
            HeightCm = c.HeightCm,
            Quantity = c.Quantity,
            IsFragile = c.IsFragile,
            IsStackable = c.IsStackable
        }).ToList();

        await _db.SaveChangesAsync(ct);
        return ToDto(shipment);
    }

    public async Task<ShipmentDto> CancelAsync(Guid id, Guid userId, string role, CancellationToken ct = default)
    {
        var shipment = await _db.Shipments.Include(s => s.CargoItems)
            .FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new DomainException("Shipment not found.", 404);

        if (role == AppRoles.BookingCustomer && shipment.CustomerUserId != userId)
        {
            throw new DomainException("You do not have permission to cancel this shipment.", 403);
        }

        if (shipment.Status is ShipmentStatus.Delivered or ShipmentStatus.Cancelled)
        {
            throw new DomainException($"Cannot cancel shipment in '{shipment.Status}' status.", 409);
        }

        shipment.Status = ShipmentStatus.Cancelled;
        shipment.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return ToDto(shipment);
    }

    private static void EnsureAccess(Shipment shipment, Guid userId, string role, string email)
    {
        if (role is AppRoles.Admin or AppRoles.Dispatcher) return;
        if (role == AppRoles.BookingCustomer && shipment.CustomerUserId == userId) return;
        if (role == AppRoles.ShipmentRecipient && shipment.RecipientEmail == email.Trim().ToLowerInvariant()) return;
        throw new DomainException("Access denied.", 403);
    }

    public static ShipmentDto ToDto(Shipment s) => new(
        s.Id,
        s.TrackingCode,
        s.CustomerUserId,
        s.SenderName,
        s.RecipientName,
        s.RecipientEmail,
        s.PickupLocation,
        s.DropLocation,
        s.PickupLatitude,
        s.PickupLongitude,
        s.DropLatitude,
        s.DropLongitude,
        s.Priority.ToString(),
        s.Status.ToString(),
        s.DeliveryDeadlineUtc,
        s.AssignedVehicleId,
        s.TotalWeightKg,
        s.TotalVolumeCm3,
        s.CargoItems.Select(c => new CargoItemDto(
            c.Id, c.Description, c.WeightKg, c.LengthCm, c.WidthCm, c.HeightCm, c.Quantity, c.IsFragile, c.IsStackable)).ToList(),
        s.CreatedAtUtc);
}
