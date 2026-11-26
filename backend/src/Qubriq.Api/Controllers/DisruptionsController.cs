using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubriq.Application.Disruptions.Dtos;
using Qubriq.Application.Disruptions.Interfaces;
using Qubriq.Domain.Common;

namespace Qubriq.Api.Controllers;

[ApiController]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher}")]
public class DisruptionsController : ControllerBase
{
    private readonly IDisruptionService _service;

    public DisruptionsController(IDisruptionService service)
    {
        _service = service;
    }

    [HttpGet("api/network/graph")]
    public async Task<ActionResult<NetworkGraphDto>> GetGraph(CancellationToken ct) =>
        Ok(await _service.GetGraphAsync(ct));

    [HttpPost("api/network/hubs")]
    public async Task<ActionResult<HubDto>> CreateHub([FromBody] CreateHubRequest request, CancellationToken ct) =>
        Ok(await _service.CreateHubAsync(request, ct));

    [HttpPost("api/network/edges")]
    public async Task<ActionResult<EdgeDto>> CreateEdge([FromBody] CreateEdgeRequest request, CancellationToken ct) =>
        Ok(await _service.CreateEdgeAsync(request, ct));

    [HttpPost("api/disruptions/analyze")]
    public async Task<ActionResult<DisruptionAnalysisResponse>> Analyze([FromBody] AnalyzeDisruptionRequest request, CancellationToken ct) =>
        Ok(await _service.AnalyzeAsync(request, ct));

    [HttpGet("api/disruptions")]
    public async Task<ActionResult<IReadOnlyList<DisruptionAnalysisResponse>>> ListEvents(CancellationToken ct) =>
        Ok(await _service.ListEventsAsync(ct));
}
