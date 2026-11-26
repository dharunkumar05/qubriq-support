namespace Qubriq.Application.Delivery.Dtos;

public record NotificationDto(Guid Id, Guid UserId, string Title, string Message, string Category, bool IsRead, DateTime CreatedAtUtc);

public record ConfirmDeliveryRequest(string Method, string ReferenceValue, string? Notes = null);

public record DeliveryConfirmationDto(
    Guid Id,
    Guid ShipmentId,
    Guid ConfirmedByUserId,
    string Method,
    string ReferenceValue,
    string? Notes,
    DateTime ConfirmedAtUtc);
