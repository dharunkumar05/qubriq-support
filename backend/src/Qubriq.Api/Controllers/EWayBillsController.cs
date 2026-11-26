using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubriq.Application.Compliance.Dtos;
using Qubriq.Application.Compliance.Interfaces;
using Qubriq.Domain.Common;

namespace Qubriq.Api.Controllers;

[ApiController]
[Route("api/ewaybills")]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher},{AppRoles.BookingCustomer}")]
public class EWayBillsController : ControllerBase
{
    private readonly IEWayBillService _service;

    public EWayBillsController(IEWayBillService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EWayBillDto>>> List(CancellationToken ct)
    {
        var id = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        return Ok(await _service.ListAsync(id, role, ct));
    }

    [HttpPost]
    public async Task<ActionResult<EWayBillDto>> Create([FromBody] CreateEWayBillRequest request, CancellationToken ct) =>
        Ok(await _service.CreateAsync(request, ct));

    [HttpPost("{id:guid}/extend")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher}")]
    public async Task<ActionResult<EWayBillDto>> Extend(Guid id, [FromBody] ExtendEWayBillRequest request, CancellationToken ct) =>
        Ok(await _service.ExtendAsync(id, request, ct));

    [HttpGet("alerts")]
    public async Task<ActionResult<IReadOnlyList<ComplianceAlertDto>>> Alerts(CancellationToken ct) =>
        Ok(await _service.ListAlertsAsync(ct));
}
