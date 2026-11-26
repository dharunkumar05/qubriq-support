using Qubriq.Application.Delivery.Dtos;

namespace Qubriq.Application.Delivery.Interfaces;

public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string body, CancellationToken ct = default);
}

public interface IDeliveryNotificationService
{
    Task<IReadOnlyList<NotificationDto>> ListForUserAsync(Guid userId, CancellationToken ct = default);
    Task<NotificationDto> MarkReadAsync(Guid id, Guid userId, CancellationToken ct = default);
    Task NotifyUserAsync(Guid userId, string? email, string title, string message, string category = "Info", CancellationToken ct = default);
    Task<DeliveryConfirmationDto> ConfirmDeliveryAsync(Guid shipmentId, Guid userId, string role, string userEmail, ConfirmDeliveryRequest request, CancellationToken ct = default);
}
