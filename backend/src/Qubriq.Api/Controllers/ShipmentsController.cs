using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubriq.Application.Shipments.Dtos;
using Qubriq.Application.Shipments.Interfaces;
using Qubriq.Domain.Common;

namespace Qubriq.Api.Controllers;

[ApiController]
[Route("api/shipments")]
[Authorize]
public class ShipmentsController : ControllerBase
{
    private readonly IShipmentService _shipments;

    public ShipmentsController(IShipmentService shipments)
    {
        _shipments = shipments;
    }

    private (Guid UserId, string Role, string Email) CurrentUser()
    {
        var id = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        return (id, role, email);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ShipmentDto>>> List(CancellationToken ct)
    {
        var (id, role, email) = CurrentUser();
        return Ok(await _shipments.ListAsync(id, role, email, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ShipmentDto>> Get(Guid id, CancellationToken ct)
    {
        var (userId, role, email) = CurrentUser();
        return Ok(await _shipments.GetByIdAsync(id, userId, role, email, ct));
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher},{AppRoles.BookingCustomer}")]
    public async Task<ActionResult<ShipmentDto>> Create([FromBody] CreateShipmentRequest request, CancellationToken ct)
    {
        var (userId, _, _) = CurrentUser();
        var created = await _shipments.CreateAsync(userId, request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher},{AppRoles.BookingCustomer}")]
    public async Task<ActionResult<ShipmentDto>> Update(Guid id, [FromBody] UpdateShipmentRequest request, CancellationToken ct)
    {
        var (userId, role, _) = CurrentUser();
        return Ok(await _shipments.UpdateAsync(id, userId, role, request, ct));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher},{AppRoles.BookingCustomer}")]
    public async Task<ActionResult<ShipmentDto>> Cancel(Guid id, CancellationToken ct)
    {
        var (userId, role, _) = CurrentUser();
        return Ok(await _shipments.CancelAsync(id, userId, role, ct));
    }
}
