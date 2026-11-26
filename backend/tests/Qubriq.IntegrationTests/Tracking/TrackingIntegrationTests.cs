using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Application.Fleet.Dtos;
using Qubriq.Application.Shipments.Dtos;
using Qubriq.Application.Tracking.Dtos;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.IntegrationTests.Infrastructure;

namespace Qubriq.IntegrationTests.Tracking;

public class TrackingIntegrationTests : IClassFixture<QubriqWebApplicationFactory>
{
    private readonly HttpClient _client;

    public TrackingIntegrationTests(QubriqWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task DispatchAndGpsPing_RecordsTimelineAndPositions()
    {
        var email = $"trk_{Guid.NewGuid():N}@qubriq.test";
        var reg = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Track Dispatcher", email, "StrongPass!123", AppRoles.Dispatcher));
        var auth = await reg.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var vRes = await _client.PostAsJsonAsync("/api/fleet/vehicles",
            new CreateVehicleRequest($"TRK{Random.Shared.Next(1000, 9999)}", "Van", 500, 300, 150, 150));
        var vehicle = await vRes.Content.ReadFromJsonAsync<VehicleDto>();

        var sRes = await _client.PostAsJsonAsync("/api/shipments",
            new CreateShipmentRequest("S", "R", "r@qubriq.test", "Origin", "Dest", 12.9, 77.5, 13.0, 80.2,
                ShipmentPriority.Standard, DateTime.UtcNow.AddDays(2),
                [new CargoItemRequest("Parcel", 20, 30, 30, 30, 1, false, true)]));
        var shipment = await sRes.Content.ReadFromJsonAsync<ShipmentDto>();

        var allocRes = await _client.PostAsJsonAsync("/api/fleet/allocate", new AllocateShipmentsRequest([shipment!.Id]));
        var alloc = await allocRes.Content.ReadFromJsonAsync<AllocationResponse>();
        var allocatedVehicleId = alloc!.Allocated.First(a => a.ShipmentId == shipment.Id).VehicleId;

        var dispatchRes = await _client.PostAsync($"/api/tracking/dispatch/{allocatedVehicleId}", null);
        dispatchRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var pingRes = await _client.PostAsJsonAsync("/api/tracking/gps",
            new RecordGpsPingRequest(allocatedVehicleId, 12.98, 77.60, 62));
        pingRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var tlRes = await _client.GetAsync($"/api/tracking/shipment/{shipment.Id}/timeline");
        tlRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var events = await tlRes.Content.ReadFromJsonAsync<List<ShipmentTimelineEventDto>>();
        events.Should().Contain(e => e.Status == "InTransit");
    }
}
