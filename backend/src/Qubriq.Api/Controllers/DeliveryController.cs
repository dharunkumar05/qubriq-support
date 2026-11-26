using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubriq.Application.Delivery.Dtos;
using Qubriq.Application.Delivery.Interfaces;
using Qubriq.Domain.Common;

namespace Qubriq.Api.Controllers;

[ApiController]
[Authorize]
public class DeliveryController : ControllerBase
{
    private readonly IDeliveryNotificationService _service;

    public DeliveryController(IDeliveryNotificationService service)
    {
        _service = service;
    }

    [HttpGet("api/notifications")]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> ListNotifications(CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await _service.ListForUserAsync(userId, ct));
    }

    [HttpPut("api/notifications/{id:guid}/read")]
    public async Task<ActionResult<NotificationDto>> MarkRead(Guid id, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await _service.MarkReadAsync(id, userId, ct));
    }

    [HttpPost("api/shipments/{id:guid}/confirm-delivery")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher},{AppRoles.ShipmentRecipient}")]
    public async Task<ActionResult<DeliveryConfirmationDto>> ConfirmDelivery(
        Guid id,
        [FromBody] ConfirmDeliveryRequest request,
        CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        return Ok(await _service.ConfirmDeliveryAsync(id, userId, role, email, request, ct));
    }
}
