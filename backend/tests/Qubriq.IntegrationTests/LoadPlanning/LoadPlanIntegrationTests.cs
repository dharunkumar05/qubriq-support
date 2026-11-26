using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Application.Fleet.Dtos;
using Qubriq.Application.LoadPlanning.Dtos;
using Qubriq.Application.Shipments.Dtos;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.IntegrationTests.Infrastructure;

namespace Qubriq.IntegrationTests.LoadPlanning;

public class LoadPlanIntegrationTests : IClassFixture<QubriqWebApplicationFactory>
{
    private readonly HttpClient _client;

    public LoadPlanIntegrationTests(QubriqWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task OptimizeLoadPlan_Returns3DPlacementsAndUtilization()
    {
        var email = $"load_{Guid.NewGuid():N}@qubriq.test";
        var reg = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Load Dispatcher", email, "StrongPass!123", AppRoles.Dispatcher));
        var auth = await reg.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var vRes = await _client.PostAsJsonAsync("/api/fleet/vehicles",
            new CreateVehicleRequest($"LP{Random.Shared.Next(1000, 9999)}", "32ft Container", 5000, 900, 240, 240));
        var vehicle = await vRes.Content.ReadFromJsonAsync<VehicleDto>();

        var sRes = await _client.PostAsJsonAsync("/api/shipments",
            new CreateShipmentRequest("S1", "R1", "r1@qubriq.test", "Hub A", "Hub B", 12.9, 77.5, 13.0, 80.2,
                ShipmentPriority.Express, DateTime.UtcNow.AddDays(2),
                [new CargoItemRequest("Pallet A", 250, 120, 100, 100, 2, false, true)]));
        var shipment = await sRes.Content.ReadFromJsonAsync<ShipmentDto>();

        var allocRes = await _client.PostAsJsonAsync("/api/fleet/allocate", new AllocateShipmentsRequest([shipment!.Id]));
        var alloc = await allocRes.Content.ReadFromJsonAsync<AllocationResponse>();
        var allocatedVehicleId = alloc!.Allocated.First(a => a.ShipmentId == shipment.Id).VehicleId;

        var lpRes = await _client.PostAsJsonAsync("/api/load-plans/optimize", new OptimizeLoadPlanRequest(allocatedVehicleId));
        lpRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var plan = await lpRes.Content.ReadFromJsonAsync<LoadPlanDto>();
        plan!.Placements.Where(p => p.ShipmentId == shipment.Id).Should().HaveCount(2);
        plan.TotalWeightKg.Should().BeGreaterThanOrEqualTo(500);
    }
}
