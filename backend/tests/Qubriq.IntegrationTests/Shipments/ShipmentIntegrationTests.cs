using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Application.Shipments.Dtos;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.IntegrationTests.Infrastructure;

namespace Qubriq.IntegrationTests.Shipments;

public class ShipmentIntegrationTests : IClassFixture<QubriqWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ShipmentIntegrationTests(QubriqWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateListAndCancelShipment_WorksForBookingCustomer()
    {
        var email = $"customer_{Guid.NewGuid():N}@qubriq.test";
        var reg = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Customer One", email, "StrongPass!123", AppRoles.BookingCustomer));
        reg.StatusCode.Should().Be(HttpStatusCode.Created);
        var auth = await reg.Content.ReadFromJsonAsync<AuthResponse>();

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var createReq = new CreateShipmentRequest(
            "Acme Corp", "Beta Retail", "beta@qubriq.test",
            "Bengaluru", "Chennai", 12.9716, 77.5946, 13.0827, 80.2707,
            ShipmentPriority.Express, DateTime.UtcNow.AddDays(2),
            [new CargoItemRequest("Electronics Pallet", 120, 100, 80, 60, 2, true, false)]);

        var createRes = await _client.PostAsJsonAsync("/api/shipments", createReq);
        createRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createRes.Content.ReadFromJsonAsync<ShipmentDto>();
        created!.TotalWeightKg.Should().Be(240);
        created.Status.Should().Be("Booked");

        var listRes = await _client.GetAsync("/api/shipments");
        listRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await listRes.Content.ReadFromJsonAsync<List<ShipmentDto>>();
        list.Should().Contain(s => s.Id == created.Id);

        var cancelRes = await _client.PostAsync($"/api/shipments/{created.Id}/cancel", null);
        cancelRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var cancelled = await cancelRes.Content.ReadFromJsonAsync<ShipmentDto>();
        cancelled!.Status.Should().Be("Cancelled");
    }
}
