using FluentAssertions;
using Qubriq.ML;

namespace Qubriq.UnitTests.ML;

public class MlPipelineTests
{
    [Fact]
    public void TrainAndPredictDelay_WorksWithTestDataset()
    {
        var tempModel = Path.Combine(Path.GetTempPath(), $"delay_test_{Guid.NewGuid():N}.zip");
        try
        {
            var rows = Enumerable.Range(0, 30).Select(i => new DelayTrainingRow
            {
                TotalWeightKg = 100 + i * 50,
                TotalVolumeM3 = 1.0f + i * 0.2f,
                PriorityScore = i % 3,
                DistanceKm = 50 + i * 30,
                HoursUntilDeadline = i % 2 == 0 ? 48f : 4f,
                IsDelayed = i % 2 == 1
            }).ToList();

            var metrics = LogisticsMlEngine.TrainAndSaveDelayModel(rows, tempModel);
            metrics.SampleCount.Should().Be(30);
            File.Exists(tempModel).Should().BeTrue();

            var pred = LogisticsMlEngine.PredictDelay(tempModel, new DelayTrainingRow
            {
                TotalWeightKg = 1200,
                TotalVolumeM3 = 5.0f,
                PriorityScore = 2,
                DistanceKm = 800,
                HoursUntilDeadline = 3
            });
            pred.Probability.Should().BeInRange(0f, 1f);
        }
        finally
        {
            if (File.Exists(tempModel)) File.Delete(tempModel);
        }
    }
}
