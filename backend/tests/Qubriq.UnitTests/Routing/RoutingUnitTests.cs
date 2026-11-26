using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Qubriq.Application.Routing.Dtos;
using Qubriq.Domain.Common;
using Qubriq.Infrastructure.Routing;

namespace Qubriq.UnitTests.Routing;

public class RoutingUnitTests
{
    [Fact]
    public async Task OpenRouteServiceProvider_FailsClearly_WhenApiKeyMissing()
    {
        Environment.SetEnvironmentVariable("ROUTING_API_KEY", null);
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var provider = new OpenRouteServiceProvider(new HttpClient(), config);

        var act = () => provider.CalculateRouteAsync([
            new RouteWaypoint(12.97, 77.59, "A"),
            new RouteWaypoint(13.08, 80.27, "B")
        ]);

        var ex = await act.Should().ThrowAsync<DomainException>();
        ex.Which.StatusCode.Should().Be(503);
        ex.Which.Message.Should().Contain("ROUTING_API_KEY");
    }
}
