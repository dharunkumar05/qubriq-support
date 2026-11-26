using Microsoft.EntityFrameworkCore;
using Qubriq.Application.Delivery.Dtos;
using Qubriq.Application.Delivery.Interfaces;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Delivery;
using Qubriq.Domain.Entities.Fleet;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.Domain.Entities.Tracking;
using Qubriq.Infrastructure.Persistence;

namespace Qubriq.Infrastructure.Delivery;

public class DeliveryNotificationService : IDeliveryNotificationService
{
    private readonly QubriqDbContext _db;
    private readonly IEmailSender _email;

    public DeliveryNotificationService(QubriqDbContext db, IEmailSender email)
    {
        _db = db;
        _email = email;
    }

    public async Task<IReadOnlyList<NotificationDto>> ListForUserAsync(Guid userId, CancellationToken ct = default)
    {
        var list = await _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(50)
            .ToListAsync(ct);

        return list.Select(n => new NotificationDto(n.Id, n.UserId, n.Title, n.Message, n.Category, n.IsRead, n.CreatedAtUtc)).ToList();
    }

    public async Task<NotificationDto> MarkReadAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct)
                ?? throw new DomainException("Notification not found.", 404);
        n.IsRead = true;
        n.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return new NotificationDto(n.Id, n.UserId, n.Title, n.Message, n.Category, n.IsRead, n.CreatedAtUtc);
    }

    public async Task NotifyUserAsync(Guid userId, string? email, string title, string message, string category = "Info", CancellationToken ct = default)
    {
        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Category = category
        });
        await _db.SaveChangesAsync(ct);

        if (!string.IsNullOrWhiteSpace(email))
        {
            await _email.SendAsync(email, title, message, ct);
        }
    }

    public async Task<DeliveryConfirmationDto> ConfirmDeliveryAsync(
        Guid shipmentId,
        Guid userId,
        string role,
        string userEmail,
        ConfirmDeliveryRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.ReferenceValue))
            throw new DomainException("Confirmation reference (OTP/Signature/PhotoRef) is required.", 400);

        var shipment = await _db.Shipments.FirstOrDefaultAsync(s => s.Id == shipmentId, ct)
                       ?? throw new DomainException("Shipment not found.", 404);

        if (role == AppRoles.ShipmentRecipient &&
            !string.Equals(shipment.RecipientEmail, userEmail.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("You are not the designated recipient for this shipment.", 403);
        }

        if (shipment.Status == ShipmentStatus.Cancelled)
            throw new DomainException("Cannot confirm delivery of a cancelled shipment.", 409);

        if (shipment.Status == ShipmentStatus.Delivered)
            throw new DomainException("Shipment is already marked as Delivered.", 409);

        var confirmation = new DeliveryConfirmation
        {
            ShipmentId = shipment.Id,
            ConfirmedByUserId = userId,
            Method = string.IsNullOrWhiteSpace(request.Method) ? "OTP" : request.Method.Trim(),
            ReferenceValue = request.ReferenceValue.Trim(),
            Notes = request.Notes?.Trim()
        };

        shipment.Status = ShipmentStatus.Delivered;
        shipment.UpdatedAtUtc = DateTime.UtcNow;

        _db.DeliveryConfirmations.Add(confirmation);
        _db.ShipmentTimelineEvents.Add(new ShipmentTimelineEvent
        {
            ShipmentId = shipment.Id,
            Status = ShipmentStatus.Delivered.ToString(),
            Location = shipment.DropLocation,
            Notes = $"Delivered ({confirmation.Method}: {confirmation.ReferenceValue})"
        });

        // Free vehicle if all assigned shipments are now Delivered/Cancelled
        if (shipment.AssignedVehicleId.HasValue)
        {
            var vehicleId = shipment.AssignedVehicleId.Value;
            var hasOtherActive = await _db.Shipments.AnyAsync(
                s => s.AssignedVehicleId == vehicleId && s.Id != shipment.Id &&
                     s.Status != ShipmentStatus.Delivered && s.Status != ShipmentStatus.Cancelled, ct);
            if (!hasOtherActive)
            {
                var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId, ct);
                if (vehicle != null && vehicle.Status != VehicleStatus.Maintenance)
                {
                    vehicle.Status = VehicleStatus.Available;
                    vehicle.UpdatedAtUtc = DateTime.UtcNow;
                }
            }
        }

        await _db.SaveChangesAsync(ct);

        var customer = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == shipment.CustomerUserId, ct);
        await NotifyUserAsync(
            shipment.CustomerUserId,
            customer?.Email,
            $"Shipment {shipment.TrackingCode} Delivered",
            $"Your shipment to {shipment.DropLocation} was confirmed delivered via {confirmation.Method}.",
            "Delivery",
            ct);

        return new DeliveryConfirmationDto(
            confirmation.Id,
            confirmation.ShipmentId,
            confirmation.ConfirmedByUserId,
            confirmation.Method,
            confirmation.ReferenceValue,
            confirmation.Notes,
            confirmation.ConfirmedAtUtc);
    }
}
