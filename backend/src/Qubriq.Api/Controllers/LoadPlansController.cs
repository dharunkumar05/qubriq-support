using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubriq.Application.LoadPlanning.Dtos;
using Qubriq.Application.LoadPlanning.Interfaces;
using Qubriq.Domain.Common;

namespace Qubriq.Api.Controllers;

[ApiController]
[Route("api/load-plans")]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher}")]
public class LoadPlansController : ControllerBase
{
    private readonly ILoadPlanningService _loadPlanning;

    public LoadPlansController(ILoadPlanningService loadPlanning)
    {
        _loadPlanning = loadPlanning;
    }

    [HttpPost("optimize")]
    public async Task<ActionResult<LoadPlanDto>> Optimize([FromBody] OptimizeLoadPlanRequest request, CancellationToken ct)
    {
        var plan = await _loadPlanning.OptimizeAsync(request, ct);
        return Ok(plan);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LoadPlanDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _loadPlanning.GetByIdAsync(id, ct));

    [HttpGet("vehicle/{vehicleId:guid}")]
    public async Task<ActionResult<LoadPlanDto>> GetLatestForVehicle(Guid vehicleId, CancellationToken ct)
    {
        var plan = await _loadPlanning.GetLatestForVehicleAsync(vehicleId, ct);
        return plan == null ? NotFound() : Ok(plan);
    }
}
