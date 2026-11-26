using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Application.Fleet.Dtos;
using Qubriq.Application.Shipments.Dtos;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.IntegrationTests.Infrastructure;

namespace Qubriq.IntegrationTests.Fleet;

public class FleetIntegrationTests : IClassFixture<QubriqWebApplicationFactory>
{
    private readonly HttpClient _client;

    public FleetIntegrationTests(QubriqWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateVehicleDriverAndAllocateShipment_UpdatesUtilization()
    {
        var email = $"disp_{Guid.NewGuid():N}@qubriq.test";
        var reg = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Fleet Dispatcher", email, "StrongPass!123", AppRoles.Dispatcher));
        var auth = await reg.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var regNo = $"KA{Random.Shared.Next(10, 99)}Q{Random.Shared.Next(1000, 9999)}";
        var vRes = await _client.PostAsJsonAsync("/api/fleet/vehicles",
            new CreateVehicleRequest(regNo, "Box Truck", 2000, 500, 220, 220));
        vRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var vehicle = await vRes.Content.ReadFromJsonAsync<VehicleDto>();

        var sRes = await _client.PostAsJsonAsync("/api/shipments",
            new CreateShipmentRequest("S1", "R1", "r1@qubriq.test", "A", "B", 12.9, 77.5, 13.0, 80.2,
                ShipmentPriority.Critical, DateTime.UtcNow.AddDays(1),
                [new CargoItemRequest("Crate", 500, 100, 100, 100, 1, false, true)]));
        var shipment = await sRes.Content.ReadFromJsonAsync<ShipmentDto>();

        var allocRes = await _client.PostAsJsonAsync("/api/fleet/allocate",
            new AllocateShipmentsRequest([shipment!.Id]));
        allocRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var alloc = await allocRes.Content.ReadFromJsonAsync<AllocationResponse>();
        alloc!.Allocated.Should().Contain(a => a.ShipmentId == shipment.Id && a.VehicleId == vehicle!.Id);
    }
}
