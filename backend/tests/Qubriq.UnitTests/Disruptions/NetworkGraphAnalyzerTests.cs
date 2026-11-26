using FluentAssertions;
using Qubriq.Application.Disruptions;

namespace Qubriq.UnitTests.Disruptions;

public class NetworkGraphAnalyzerTests
{
    [Fact]
    public void FindShortestPath_FindsAlternativeRoute_WhenDirectEdgeBlocked()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();

        var nodes = new List<GraphNode>
        {
            new(a, "BLR", "Bengaluru", true),
            new(b, "HYD", "Hyderabad", true),
            new(c, "MAA", "Chennai", true),
        };

        var directEdgeId = Guid.NewGuid();
        var edges = new List<GraphEdge>
        {
            new(directEdgeId, a, c, 350, 360, false),
            new(Guid.NewGuid(), a, b, 570, 540, false),
            new(Guid.NewGuid(), b, c, 620, 600, false),
        };

        var alt = NetworkGraphAnalyzer.FindShortestPath(nodes, edges, a, c,
            excludedEdgeIds: new HashSet<Guid> { directEdgeId });

        alt.Found.Should().BeTrue();
        alt.HubPath.Should().Equal("Bengaluru", "Hyderabad", "Chennai");
        alt.TotalDistanceKm.Should().Be(1190);
    }
}
