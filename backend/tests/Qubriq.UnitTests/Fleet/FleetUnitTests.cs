using FluentAssertions;
using Qubriq.Application.Fleet.Dtos;
using Qubriq.Application.Fleet.Validators;

namespace Qubriq.UnitTests.Fleet;

public class FleetUnitTests
{
    [Fact]
    public void CreateVehicleValidator_RejectsNonPositiveCapacity()
    {
        var validator = new CreateVehicleRequestValidator();
        var req = new CreateVehicleRequest("KA01AB1234", "Truck", 0, 500, 200, 200);
        validator.Validate(req).IsValid.Should().BeFalse();
    }
}
