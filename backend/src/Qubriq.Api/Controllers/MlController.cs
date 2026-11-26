using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubriq.Application.ML.Dtos;
using Qubriq.Application.ML.Interfaces;
using Qubriq.Domain.Common;

namespace Qubriq.Api.Controllers;

[ApiController]
[Route("api/ml")]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Dispatcher}")]
public class MlController : ControllerBase
{
    private readonly IMlPredictionService _ml;

    public MlController(IMlPredictionService ml)
    {
        _ml = ml;
    }

    [HttpPost("train")]
    public async Task<ActionResult<TrainModelsResult>> Train(CancellationToken ct) =>
        Ok(await _ml.TrainAllAsync(ct));

    [HttpGet("models")]
    public async Task<ActionResult<IReadOnlyList<MlModelVersionDto>>> ListModels(CancellationToken ct) =>
        Ok(await _ml.ListModelsAsync(ct));

    [HttpPost("predict/delay")]
    public async Task<ActionResult<PredictionResponse>> PredictDelay([FromBody] PredictDelayRequest request, CancellationToken ct) =>
        Ok(await _ml.PredictDelayAsync(request, ct));

    [HttpPost("predict/breakdown")]
    public async Task<ActionResult<PredictionResponse>> PredictBreakdown([FromBody] PredictBreakdownRequest request, CancellationToken ct) =>
        Ok(await _ml.PredictBreakdownAsync(request, ct));

    [HttpPost("predict/exception")]
    public async Task<ActionResult<PredictionResponse>> PredictException([FromBody] PredictExceptionRequest request, CancellationToken ct) =>
        Ok(await _ml.PredictExceptionAsync(request, ct));
}
