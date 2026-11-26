using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubriq.Application.Routing.Dtos;
using Qubriq.Application.Routing.Interfaces;
using Qubriq.Domain.Common;

namespace Qubriq.Api.Controllers;

[ApiController]
[Route("api/routes")]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher}")]
public class RoutesController : ControllerBase
{
    private readonly IRoutePlanningService _routes;

    public RoutesController(IRoutePlanningService routes)
    {
        _routes = routes;
    }

    [HttpPost("plan")]
    public async Task<ActionResult<RoutePlanDto>> Plan([FromBody] PlanRouteRequest request, CancellationToken ct) =>
        Ok(await _routes.PlanRouteAsync(request, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RoutePlanDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _routes.GetByIdAsync(id, ct));

    [HttpGet("vehicle/{vehicleId:guid}")]
    public async Task<ActionResult<RoutePlanDto>> GetLatestForVehicle(Guid vehicleId, CancellationToken ct)
    {
        var plan = await _routes.GetLatestForVehicleAsync(vehicleId, ct);
        return plan == null ? NotFound() : Ok(plan);
    }
}
