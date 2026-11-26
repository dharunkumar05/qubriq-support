using FluentAssertions;
using Qubriq.Application.LoadPlanning;

namespace Qubriq.UnitTests.LoadPlanning;

public class BinPacker3DTests
{
    [Fact]
    public void Pack_PlacesLastDropCloserToCabAndHeavierLower()
    {
        var items = new List<PackableItem>
        {
            new(Guid.NewGuid(), Guid.NewGuid(), "FirstDrop", 1, 1, 50, 100, 100, 100, false, true),
            new(Guid.NewGuid(), Guid.NewGuid(), "LastDrop", 2, 1, 100, 100, 100, 100, false, true),
        };

        var result = BinPacker3D.Pack(400, 120, 200, 1000, items);

        result.Placed.Should().HaveCount(2);
        var lastDrop = result.Placed.First(p => p.Description == "LastDrop");
        var firstDrop = result.Placed.First(p => p.Description == "FirstDrop");
        lastDrop.X.Should().BeLessThan(firstDrop.X);
        lastDrop.Y.Should().Be(0);
    }

    [Fact]
    public void Pack_ReportsUnplacedReason_WhenWeightExceeded()
    {
        var items = new List<PackableItem>
        {
            new(Guid.NewGuid(), Guid.NewGuid(), "HeavyGenerator", 1, 2, 600, 100, 100, 100, false, true),
        };

        var result = BinPacker3D.Pack(400, 200, 200, 500, items);
        result.Placed.Should().BeEmpty();
        result.Unplaced.Should().ContainSingle(u => u.Reason.Contains("weight"));
    }
}
