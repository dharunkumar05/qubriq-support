using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubriq.Application.Tracking.Dtos;
using Qubriq.Application.Tracking.Interfaces;
using Qubriq.Domain.Common;

namespace Qubriq.Api.Controllers;

[ApiController]
[Route("api/tracking")]
[Authorize]
public class TrackingController : ControllerBase
{
    private readonly ITrackingService _tracking;

    public TrackingController(ITrackingService tracking)
    {
        _tracking = tracking;
    }

    [HttpPost("gps")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher}")]
    public async Task<ActionResult<GpsPingDto>> RecordGps([FromBody] RecordGpsPingRequest request, CancellationToken ct) =>
        Ok(await _tracking.RecordGpsPingAsync(request, ct));

    [HttpPost("dispatch/{vehicleId:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher}")]
    public async Task<ActionResult<object>> Dispatch(Guid vehicleId, CancellationToken ct)
    {
        var count = await _tracking.DispatchVehicleAsync(vehicleId, ct);
        return Ok(new { dispatchedShipments = count });
    }

    [HttpGet("vehicle/{vehicleId:guid}")]
    public async Task<ActionResult<IReadOnlyList<GpsPingDto>>> GetVehiclePings(Guid vehicleId, CancellationToken ct) =>
        Ok(await _tracking.GetVehiclePingsAsync(vehicleId, ct));

    [HttpGet("shipment/{shipmentId:guid}/timeline")]
    public async Task<ActionResult<IReadOnlyList<ShipmentTimelineEventDto>>> GetTimeline(Guid shipmentId, CancellationToken ct) =>
        Ok(await _tracking.GetShipmentTimelineAsync(shipmentId, ct));
}
