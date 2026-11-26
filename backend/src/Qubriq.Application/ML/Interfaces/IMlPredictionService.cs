using Qubriq.Application.ML.Dtos;

namespace Qubriq.Application.ML.Interfaces;

public interface IMlPredictionService
{
    Task<TrainModelsResult> TrainAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MlModelVersionDto>> ListModelsAsync(CancellationToken ct = default);
    Task<PredictionResponse> PredictDelayAsync(PredictDelayRequest request, CancellationToken ct = default);
    Task<PredictionResponse> PredictBreakdownAsync(PredictBreakdownRequest request, CancellationToken ct = default);
    Task<PredictionResponse> PredictExceptionAsync(PredictExceptionRequest request, CancellationToken ct = default);
}
