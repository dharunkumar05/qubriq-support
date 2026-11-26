using Microsoft.ML;
using Microsoft.ML.Data;

namespace Qubriq.ML;

public class DelayTrainingRow
{
    public float TotalWeightKg { get; set; }
    public float TotalVolumeM3 { get; set; }
    public float PriorityScore { get; set; }
    public float DistanceKm { get; set; }
    public float HoursUntilDeadline { get; set; }
    [ColumnName("Label")]
    public bool IsDelayed { get; set; }
}

public class BreakdownTrainingRow
{
    public float CapacityKg { get; set; }
    public float ActiveLoadKg { get; set; }
    public float TotalGpsPings { get; set; }
    public float AvgSpeedKmh { get; set; }
    [ColumnName("Label")]
    public bool HasBreakdown { get; set; }
}

public class ExceptionTrainingRow
{
    public float TotalWeightKg { get; set; }
    public float FragileItemCount { get; set; }
    public float PriorityScore { get; set; }
    public float ComplianceAlertCount { get; set; }
    [ColumnName("Label")]
    public bool HasException { get; set; }
}

public class BinaryRiskPrediction
{
    [ColumnName("PredictedLabel")]
    public bool PredictedLabel { get; set; }
    public float Probability { get; set; }
    public float Score { get; set; }
}

public record MlTrainingMetrics(double Accuracy, double Auc, double F1Score, int SampleCount);

public static class LogisticsMlEngine
{
    public const int MinimumSamplesRequired = 20;

    public static MlTrainingMetrics TrainAndSaveDelayModel(IEnumerable<DelayTrainingRow> rows, string outputModelPath) =>
        TrainBinaryModel(rows, outputModelPath,
            nameof(DelayTrainingRow.TotalWeightKg),
            nameof(DelayTrainingRow.TotalVolumeM3),
            nameof(DelayTrainingRow.PriorityScore),
            nameof(DelayTrainingRow.DistanceKm),
            nameof(DelayTrainingRow.HoursUntilDeadline));

    public static MlTrainingMetrics TrainAndSaveBreakdownModel(IEnumerable<BreakdownTrainingRow> rows, string outputModelPath) =>
        TrainBinaryModel(rows, outputModelPath,
            nameof(BreakdownTrainingRow.CapacityKg),
            nameof(BreakdownTrainingRow.ActiveLoadKg),
            nameof(BreakdownTrainingRow.TotalGpsPings),
            nameof(BreakdownTrainingRow.AvgSpeedKmh));

    public static MlTrainingMetrics TrainAndSaveExceptionModel(IEnumerable<ExceptionTrainingRow> rows, string outputModelPath) =>
        TrainBinaryModel(rows, outputModelPath,
            nameof(ExceptionTrainingRow.TotalWeightKg),
            nameof(ExceptionTrainingRow.FragileItemCount),
            nameof(ExceptionTrainingRow.PriorityScore),
            nameof(ExceptionTrainingRow.ComplianceAlertCount));

    public static BinaryRiskPrediction PredictDelay(string modelPath, DelayTrainingRow input) =>
        Predict<DelayTrainingRow>(modelPath, input);

    public static BinaryRiskPrediction PredictBreakdown(string modelPath, BreakdownTrainingRow input) =>
        Predict<BreakdownTrainingRow>(modelPath, input);

    public static BinaryRiskPrediction PredictException(string modelPath, ExceptionTrainingRow input) =>
        Predict<ExceptionTrainingRow>(modelPath, input);

    private static MlTrainingMetrics TrainBinaryModel<T>(
        IEnumerable<T> rows,
        string outputModelPath,
        params string[] featureColumns) where T : class
    {
        var list = rows.ToList();
        if (list.Count < MinimumSamplesRequired)
        {
            throw new InvalidOperationException($"Insufficient samples: {list.Count} < {MinimumSamplesRequired}.");
        }

        var mlContext = new MLContext(seed: 42);
        var data = mlContext.Data.LoadFromEnumerable(list);
        var split = mlContext.Data.TrainTestSplit(data, testFraction: 0.2, seed: 42);

        var pipeline = mlContext.Transforms.Concatenate("Features", featureColumns)
            .Append(mlContext.Transforms.NormalizeMinMax("Features"))
            .Append(mlContext.BinaryClassification.Trainers.SdcaLogisticRegression(labelColumnName: "Label", featureColumnName: "Features"));

        var model = pipeline.Fit(split.TrainSet);
        var predictions = model.Transform(split.TestSet);
        var metrics = mlContext.BinaryClassification.Evaluate(predictions, labelColumnName: "Label");

        var dir = Path.GetDirectoryName(outputModelPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        mlContext.Model.Save(model, data.Schema, outputModelPath);

        double auc = double.IsNaN(metrics.AreaUnderRocCurve) ? 0.5 : Math.Round(metrics.AreaUnderRocCurve, 4);
        double f1 = double.IsNaN(metrics.F1Score) ? 0.0 : Math.Round(metrics.F1Score, 4);
        return new MlTrainingMetrics(Math.Round(metrics.Accuracy, 4), auc, f1, list.Count);
    }

    private static BinaryRiskPrediction Predict<T>(string modelPath, T input) where T : class
    {
        var mlContext = new MLContext(seed: 42);
        var model = mlContext.Model.Load(modelPath, out _);
        var engine = mlContext.Model.CreatePredictionEngine<T, BinaryRiskPrediction>(model);
        return engine.Predict(input);
    }
}
