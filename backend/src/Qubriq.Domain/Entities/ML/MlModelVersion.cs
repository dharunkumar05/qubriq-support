using Qubriq.Domain.Common;

namespace Qubriq.Domain.Entities.ML;

public class MlModelVersion : BaseEntity
{
    public string ModelType { get; set; } = string.Empty; // delivery_delay | vehicle_breakdown | shipment_exception
    public int Version { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public int TrainingSamples { get; set; }
    public double Accuracy { get; set; }
    public double Auc { get; set; }
    public double F1Score { get; set; }
    public DateTime TrainedAtUtc { get; set; } = DateTime.UtcNow;
}
