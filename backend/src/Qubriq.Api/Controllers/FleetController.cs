using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubriq.Application.Fleet.Dtos;
using Qubriq.Application.Fleet.Interfaces;
using Qubriq.Domain.Common;

namespace Qubriq.Api.Controllers;

[ApiController]
[Route("api/fleet")]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher}")]
public class FleetController : ControllerBase
{
    private readonly IFleetService _fleet;

    public FleetController(IFleetService fleet)
    {
        _fleet = fleet;
    }

    [HttpGet("vehicles")]
    public async Task<ActionResult<IReadOnlyList<VehicleDto>>> ListVehicles(CancellationToken ct) =>
        Ok(await _fleet.ListVehiclesAsync(ct));

    [HttpPost("vehicles")]
    public async Task<ActionResult<VehicleDto>> CreateVehicle([FromBody] CreateVehicleRequest request, CancellationToken ct)
    {
        var created = await _fleet.CreateVehicleAsync(request, ct);
        return CreatedAtAction(nameof(ListVehicles), new { id = created.Id }, created);
    }

    [HttpPut("vehicles/{id:guid}")]
    public async Task<ActionResult<VehicleDto>> UpdateVehicle(Guid id, [FromBody] UpdateVehicleRequest request, CancellationToken ct) =>
        Ok(await _fleet.UpdateVehicleAsync(id, request, ct));

    [HttpDelete("vehicles/{id:guid}")]
    public async Task<IActionResult> DeleteVehicle(Guid id, CancellationToken ct)
    {
        await _fleet.DeleteVehicleAsync(id, ct);
        return NoContent();
    }

    [HttpGet("drivers")]
    public async Task<ActionResult<IReadOnlyList<DriverDto>>> ListDrivers(CancellationToken ct) =>
        Ok(await _fleet.ListDriversAsync(ct));

    [HttpPost("drivers")]
    public async Task<ActionResult<DriverDto>> CreateDriver([FromBody] CreateDriverRequest request, CancellationToken ct) =>
        Ok(await _fleet.CreateDriverAsync(request, ct));

    [HttpPost("vehicles/{id:guid}/assign-driver")]
    public async Task<ActionResult<VehicleDto>> AssignDriver(Guid id, [FromBody] AssignDriverRequest request, CancellationToken ct) =>
        Ok(await _fleet.AssignDriverAsync(id, request, ct));

    [HttpPost("allocate")]
    public async Task<ActionResult<AllocationResponse>> Allocate([FromBody] AllocateShipmentsRequest request, CancellationToken ct) =>
        Ok(await _fleet.AllocateShipmentsAsync(request, ct));
}
