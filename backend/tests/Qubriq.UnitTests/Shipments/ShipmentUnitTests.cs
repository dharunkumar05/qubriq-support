using FluentAssertions;
using Qubriq.Application.Shipments.Dtos;
using Qubriq.Application.Shipments.Validators;
using Qubriq.Domain.Entities.Shipments;

namespace Qubriq.UnitTests.Shipments;

public class ShipmentUnitTests
{
    [Fact]
    public void TotalWeightAndVolume_CalculatesAcrossQuantities()
    {
        var shipment = new Shipment
        {
            CargoItems =
            [
                new CargoItem { WeightKg = 25, LengthCm = 100, WidthCm = 50, HeightCm = 40, Quantity = 2 },
                new CargoItem { WeightKg = 10, LengthCm = 20, WidthCm = 20, HeightCm = 20, Quantity = 3 }
            ]
        };

        shipment.TotalWeightKg.Should().Be(80);
        shipment.TotalVolumeCm3.Should().Be(2 * 200_000 + 3 * 8_000);
    }

    [Fact]
    public void CreateShipmentValidator_RejectsEmptyCargoItems()
    {
        var validator = new CreateShipmentRequestValidator();
        var req = new CreateShipmentRequest(
            "Sender", "Recipient", "rec@qubriq.test",
            "Hub A", "Hub B", 12.9, 77.5, 13.0, 80.2,
            ShipmentPriority.Express, DateTime.UtcNow.AddDays(2), []);

        var result = validator.Validate(req);
        result.IsValid.Should().BeFalse();
    }
}
