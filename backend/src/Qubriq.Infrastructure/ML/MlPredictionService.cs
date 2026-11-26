using Microsoft.EntityFrameworkCore;
using Qubriq.Application.ML.Dtos;
using Qubriq.Application.ML.Interfaces;
using Qubriq.Domain.Entities.ML;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.Infrastructure.Persistence;
using Qubriq.ML;

namespace Qubriq.Infrastructure.ML;

public class MlPredictionService : IMlPredictionService
{
    private readonly QubriqDbContext _db;
    private readonly string _modelsDir;

    public MlPredictionService(QubriqDbContext db)
    {
        _db = db;
        _modelsDir = Path.Combine(AppContext.BaseDirectory, "ml_models");
    }

    public async Task<IReadOnlyList<MlModelVersionDto>> ListModelsAsync(CancellationToken ct = default)
    {
        var models = await _db.MlModelVersions.AsNoTracking()
            .OrderByDescending(m => m.TrainedAtUtc)
            .ToListAsync(ct);
        return models.Select(m => new MlModelVersionDto(
            m.Id, m.ModelType, m.Version, m.TrainingSamples, m.Accuracy, m.Auc, m.F1Score, m.TrainedAtUtc)).ToList();
    }

    public async Task<TrainModelsResult> TrainAllAsync(CancellationToken ct = default)
    {
        var outcomes = new List<ModelTrainingOutcome>
        {
            await TrainDelayAsync(ct),
            await TrainBreakdownAsync(ct),
            await TrainExceptionAsync(ct)
        };
        await _db.SaveChangesAsync(ct);
        return new TrainModelsResult(outcomes);
    }

    private async Task<ModelTrainingOutcome> TrainDelayAsync(CancellationToken ct)
    {
        var shipments = await _db.Shipments.Include(s => s.CargoItems).AsNoTracking()
            .Where(s => s.Status == ShipmentStatus.Delivered || s.Status == ShipmentStatus.Exception)
            .ToListAsync(ct);

        if (shipments.Count < LogisticsMlEngine.MinimumSamplesRequired)
        {
            return new ModelTrainingOutcome("delivery_delay", "insufficient_data",
                "Not enough completed shipments in MySQL to train delivery delay model.",
                LogisticsMlEngine.MinimumSamplesRequired, shipments.Count);
        }

        var rows = shipments.Select(s => new DelayTrainingRow
        {
            TotalWeightKg = (float)s.TotalWeightKg,
            TotalVolumeM3 = (float)(s.TotalVolumeCm3 / 1_000_000.0),
            PriorityScore = (float)s.Priority,
            DistanceKm = (float)HaversineKm(s.PickupLatitude, s.PickupLongitude, s.DropLatitude, s.DropLongitude),
            HoursUntilDeadline = (float)Math.Max(1, (s.DeliveryDeadlineUtc - s.CreatedAtUtc).TotalHours),
            IsDelayed = (s.UpdatedAtUtc ?? DateTime.UtcNow) > s.DeliveryDeadlineUtc
        }).ToList();

        if (rows.Select(r => r.IsDelayed).Distinct().Count() < 2)
        {
            return new ModelTrainingOutcome("delivery_delay", "insufficient_data",
                "Historical shipments lack both on-time and delayed examples.",
                LogisticsMlEngine.MinimumSamplesRequired, rows.Count);
        }

        return await SaveModelAsync("delivery_delay",
            path => LogisticsMlEngine.TrainAndSaveDelayModel(rows, path), ct);
    }

    private async Task<ModelTrainingOutcome> TrainBreakdownAsync(CancellationToken ct)
    {
        var vehicles = await _db.Vehicles.AsNoTracking().ToListAsync(ct);
        if (vehicles.Count < LogisticsMlEngine.MinimumSamplesRequired)
        {
            return new ModelTrainingOutcome("vehicle_breakdown", "insufficient_data",
                "Not enough vehicle records in MySQL to train breakdown risk model.",
                LogisticsMlEngine.MinimumSamplesRequired, vehicles.Count);
        }

        var rows = new List<BreakdownTrainingRow>();
        foreach (var v in vehicles)
        {
            var pings = await _db.GpsPings.AsNoTracking().Where(p => p.VehicleId == v.Id).ToListAsync(ct);
            rows.Add(new BreakdownTrainingRow
            {
                CapacityKg = (float)v.CapacityKg,
                ActiveLoadKg = 0f,
                TotalGpsPings = pings.Count,
                AvgSpeedKmh = pings.Count > 0 ? (float)pings.Average(p => p.SpeedKmh) : 0f,
                HasBreakdown = v.Status == Domain.Entities.Fleet.VehicleStatus.Maintenance
            });
        }

        if (rows.Select(r => r.HasBreakdown).Distinct().Count() < 2)
        {
            return new ModelTrainingOutcome("vehicle_breakdown", "insufficient_data",
                "Historical vehicles lack both healthy and maintenance/breakdown examples.",
                LogisticsMlEngine.MinimumSamplesRequired, rows.Count);
        }

        return await SaveModelAsync("vehicle_breakdown",
            path => LogisticsMlEngine.TrainAndSaveBreakdownModel(rows, path), ct);
    }

    private async Task<ModelTrainingOutcome> TrainExceptionAsync(CancellationToken ct)
    {
        var shipments = await _db.Shipments.Include(s => s.CargoItems).AsNoTracking()
            .Where(s => s.Status == ShipmentStatus.Delivered || s.Status == ShipmentStatus.Exception)
            .ToListAsync(ct);

        if (shipments.Count < LogisticsMlEngine.MinimumSamplesRequired)
        {
            return new ModelTrainingOutcome("shipment_exception", "insufficient_data",
                "Not enough completed shipments in MySQL to train exception risk model.",
                LogisticsMlEngine.MinimumSamplesRequired, shipments.Count);
        }

        var alertCounts = await _db.ComplianceAlerts.AsNoTracking()
            .GroupBy(a => a.ShipmentId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), ct);

        var rows = shipments.Select(s => new ExceptionTrainingRow
        {
            TotalWeightKg = (float)s.TotalWeightKg,
            FragileItemCount = s.CargoItems.Count(c => c.IsFragile),
            PriorityScore = (float)s.Priority,
            ComplianceAlertCount = alertCounts.TryGetValue(s.Id, out var c) ? c : 0,
            HasException = s.Status == ShipmentStatus.Exception
        }).ToList();

        if (rows.Select(r => r.HasException).Distinct().Count() < 2)
        {
            return new ModelTrainingOutcome("shipment_exception", "insufficient_data",
                "Historical shipments lack both normal and exception examples.",
                LogisticsMlEngine.MinimumSamplesRequired, rows.Count);
        }

        return await SaveModelAsync("shipment_exception",
            path => LogisticsMlEngine.TrainAndSaveExceptionModel(rows, path), ct);
    }

    private async Task<ModelTrainingOutcome> SaveModelAsync(
        string modelType,
        Func<string, MlTrainingMetrics> trainer,
        CancellationToken ct)
    {
        var nextVersion = (await _db.MlModelVersions
            .Where(m => m.ModelType == modelType)
            .MaxAsync(m => (int?)m.Version, ct) ?? 0) + 1;

        var path = Path.Combine(_modelsDir, $"{modelType}_v{nextVersion}.zip");
        var metrics = trainer(path);

        _db.MlModelVersions.Add(new MlModelVersion
        {
            ModelType = modelType,
            Version = nextVersion,
            FilePath = path,
            TrainingSamples = metrics.SampleCount,
            Accuracy = metrics.Accuracy,
            Auc = metrics.Auc,
            F1Score = metrics.F1Score
        });

        return new ModelTrainingOutcome(modelType, "trained", "Model trained successfully.",
            LogisticsMlEngine.MinimumSamplesRequired, metrics.SampleCount,
            nextVersion, metrics.Accuracy, metrics.Auc, metrics.F1Score);
    }

    public async Task<PredictionResponse> PredictDelayAsync(PredictDelayRequest req, CancellationToken ct = default)
    {
        var model = await GetLatestModelAsync("delivery_delay", ct);
        if (model == null)
        {
            var count = await _db.Shipments.CountAsync(s => s.Status == ShipmentStatus.Delivered || s.Status == ShipmentStatus.Exception, ct);
            return Insufficient("delivery_delay", count);
        }
        var pred = LogisticsMlEngine.PredictDelay(model.FilePath, new DelayTrainingRow
        {
            TotalWeightKg = (float)req.TotalWeightKg,
            TotalVolumeM3 = (float)req.TotalVolumeM3,
            PriorityScore = req.PriorityScore,
            DistanceKm = (float)req.DistanceKm,
            HoursUntilDeadline = (float)req.HoursUntilDeadline
        });
        return new PredictionResponse("ok", "delivery_delay", pred.PredictedLabel, Math.Round(pred.Probability, 4),
            model.Version, LogisticsMlEngine.MinimumSamplesRequired, model.TrainingSamples, "Prediction generated from trained ML.NET model.");
    }

    public async Task<PredictionResponse> PredictBreakdownAsync(PredictBreakdownRequest req, CancellationToken ct = default)
    {
        var model = await GetLatestModelAsync("vehicle_breakdown", ct);
        if (model == null)
        {
            var count = await _db.Vehicles.CountAsync(ct);
            return Insufficient("vehicle_breakdown", count);
        }
        var pred = LogisticsMlEngine.PredictBreakdown(model.FilePath, new BreakdownTrainingRow
        {
            CapacityKg = (float)req.CapacityKg,
            ActiveLoadKg = (float)req.ActiveLoadKg,
            TotalGpsPings = req.TotalGpsPings,
            AvgSpeedKmh = (float)req.AvgSpeedKmh
        });
        return new PredictionResponse("ok", "vehicle_breakdown", pred.PredictedLabel, Math.Round(pred.Probability, 4),
            model.Version, LogisticsMlEngine.MinimumSamplesRequired, model.TrainingSamples, "Prediction generated from trained ML.NET model.");
    }

    public async Task<PredictionResponse> PredictExceptionAsync(PredictExceptionRequest req, CancellationToken ct = default)
    {
        var model = await GetLatestModelAsync("shipment_exception", ct);
        if (model == null)
        {
            var count = await _db.Shipments.CountAsync(s => s.Status == ShipmentStatus.Delivered || s.Status == ShipmentStatus.Exception, ct);
            return Insufficient("shipment_exception", count);
        }
        var pred = LogisticsMlEngine.PredictException(model.FilePath, new ExceptionTrainingRow
        {
            TotalWeightKg = (float)req.TotalWeightKg,
            FragileItemCount = req.FragileItemCount,
            PriorityScore = req.PriorityScore,
            ComplianceAlertCount = req.ComplianceAlertCount
        });
        return new PredictionResponse("ok", "shipment_exception", pred.PredictedLabel, Math.Round(pred.Probability, 4),
            model.Version, LogisticsMlEngine.MinimumSamplesRequired, model.TrainingSamples, "Prediction generated from trained ML.NET model.");
    }

    private async Task<MlModelVersion?> GetLatestModelAsync(string modelType, CancellationToken ct) =>
        await _db.MlModelVersions.AsNoTracking()
            .Where(m => m.ModelType == modelType)
            .OrderByDescending(m => m.Version)
            .FirstOrDefaultAsync(ct);

    private static PredictionResponse Insufficient(string modelType, int currentSamples) => new(
        "insufficient_data",
        modelType,
        null,
        null,
        null,
        LogisticsMlEngine.MinimumSamplesRequired,
        currentSamples,
        $"Insufficient historical operational data ({currentSamples}/{LogisticsMlEngine.MinimumSamplesRequired} samples) to train and serve '{modelType}'.");

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0;
        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        var dLon = (lon2 - lon1) * Math.PI / 180.0;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
