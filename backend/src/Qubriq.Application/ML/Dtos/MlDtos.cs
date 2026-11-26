namespace Qubriq.Application.ML.Dtos;

public record TrainModelsResult(IReadOnlyList<ModelTrainingOutcome> Outcomes);
public record ModelTrainingOutcome(
    string ModelType,
    string Status,
    string Message,
    int RequiredSamples,
    int CurrentSamples,
    int? Version = null,
    double? Accuracy = null,
    double? Auc = null,
    double? F1Score = null);

public record MlModelVersionDto(
    Guid Id,
    string ModelType,
    int Version,
    int TrainingSamples,
    double Accuracy,
    double Auc,
    double F1Score,
    DateTime TrainedAtUtc);

public record PredictDelayRequest(double TotalWeightKg, double TotalVolumeM3, int PriorityScore, double DistanceKm, double HoursUntilDeadline);
public record PredictBreakdownRequest(double CapacityKg, double ActiveLoadKg, int TotalGpsPings, double AvgSpeedKmh);
public record PredictExceptionRequest(double TotalWeightKg, int FragileItemCount, int PriorityScore, int ComplianceAlertCount);

public record PredictionResponse(
    string Status, // "ok" | "insufficient_data"
    string ModelType,
    bool? AtRisk,
    double? RiskProbability,
    int? ModelVersion,
    int RequiredSamples,
    int CurrentSamples,
    string Message);
