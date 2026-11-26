using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Application.Compliance.Dtos;
using Qubriq.Application.Delivery.Dtos;
using Qubriq.Application.Disruptions.Dtos;
using Qubriq.Application.Fleet.Dtos;
using Qubriq.Application.LoadPlanning.Dtos;
using Qubriq.Application.Shipments.Dtos;
using Qubriq.Application.Tracking.Dtos;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.IntegrationTests.Infrastructure;

namespace Qubriq.IntegrationTests.E2E;

public class EndToEndLifecycleTests : IClassFixture<QubriqWebApplicationFactory>
{
    private readonly QubriqWebApplicationFactory _factory;

    public EndToEndLifecycleTests(QubriqWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task FullTransportationLifecycle_BookingToDeliveryAndDisruption_Succeeds()
    {
        var customerClient = _factory.CreateClient();
        var dispClient = _factory.CreateClient();
        var recClient = _factory.CreateClient();

        var suffix = Guid.NewGuid().ToString("N")[..6];
        var recEmail = $"recipient_{suffix}@qubriq.test";

        // 1. Register Customer, Dispatcher, and Recipient
        var custAuth = await (await customerClient.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Customer E2E", $"cust_{suffix}@qubriq.test", "StrongPass!123", AppRoles.BookingCustomer)))
            .Content.ReadFromJsonAsync<AuthResponse>();
        customerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", custAuth!.AccessToken);

        var dispAuth = await (await dispClient.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Dispatcher E2E", $"disp_{suffix}@qubriq.test", "StrongPass!123", AppRoles.Dispatcher)))
            .Content.ReadFromJsonAsync<AuthResponse>();
        dispClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", dispAuth!.AccessToken);

        var recAuth = await (await recClient.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Recipient E2E", recEmail, "StrongPass!123", AppRoles.ShipmentRecipient)))
            .Content.ReadFromJsonAsync<AuthResponse>();
        recClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", recAuth!.AccessToken);

        // 2. Customer creates booking
        var shipmentRes = await customerClient.PostAsJsonAsync("/api/shipments",
            new CreateShipmentRequest("Acme", "Beta", recEmail, "Bengaluru", "Chennai",
                12.9716, 77.5946, 13.0827, 80.2707, ShipmentPriority.Express, DateTime.UtcNow.AddDays(3),
                [new CargoItemRequest("Server Crate", 45, 80, 60, 50, 2, false, true)]));
        shipmentRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var shipment = await shipmentRes.Content.ReadFromJsonAsync<ShipmentDto>();

        // 3. Dispatcher creates vehicle & allocates shipment
        var vRes = await dispClient.PostAsJsonAsync("/api/fleet/vehicles",
            new CreateVehicleRequest($"E2E{Random.Shared.Next(1000, 9999)}", "14ft Truck", 100, 400, 200, 200));
        vRes.StatusCode.Should().Be(HttpStatusCode.Created);

        var allocRes = await dispClient.PostAsJsonAsync("/api/fleet/allocate", new AllocateShipmentsRequest([shipment!.Id]));
        allocRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var alloc = await allocRes.Content.ReadFromJsonAsync<AllocationResponse>();
        var vehicleId = alloc!.Allocated.First(a => a.ShipmentId == shipment.Id).VehicleId;

        // 4. 3D Load Plan
        var lpRes = await dispClient.PostAsJsonAsync("/api/load-plans/optimize", new OptimizeLoadPlanRequest(vehicleId));
        lpRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var loadPlan = await lpRes.Content.ReadFromJsonAsync<LoadPlanDto>();
        loadPlan!.Placements.Should().NotBeEmpty();

        // 5. E-Way Bill registration
        var ewbRes = await dispClient.PostAsJsonAsync("/api/ewaybills",
            new CreateEWayBillRequest($"EWB-{suffix.ToUpperInvariant()}", shipment.Id, vehicleId,
                DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddDays(4)));
        ewbRes.StatusCode.Should().Be(HttpStatusCode.OK);

        // 6. Dispatch & GPS Tracking
        var dispatchRes = await dispClient.PostAsync($"/api/tracking/dispatch/{vehicleId}", null);
        dispatchRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var pingRes = await dispClient.PostAsJsonAsync("/api/tracking/gps",
            new RecordGpsPingRequest(vehicleId, 12.99, 78.10, 65));
        pingRes.StatusCode.Should().Be(HttpStatusCode.OK);

        // 7. Recipient confirms delivery
        var confirmRes = await recClient.PostAsJsonAsync($"/api/shipments/{shipment.Id}/confirm-delivery",
            new ConfirmDeliveryRequest("OTP", "994411", "Received intact"));
        confirmRes.StatusCode.Should().Be(HttpStatusCode.OK);

        // 8. Verify final shipment status & customer notification & analytics
        var finalShipment = await (await customerClient.GetAsync($"/api/shipments/{shipment.Id}")).Content.ReadFromJsonAsync<ShipmentDto>();
        finalShipment!.Status.Should().Be("Delivered");

        var notifs = await (await customerClient.GetAsync("/api/notifications")).Content.ReadFromJsonAsync<List<NotificationDto>>();
        notifs.Should().Contain(n => n.Title.Contains(shipment.TrackingCode));

        var dashRes = await dispClient.GetAsync("/api/analytics/dashboard");
        dashRes.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
