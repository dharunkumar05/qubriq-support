using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Application.Compliance.Dtos;
using Qubriq.Application.Shipments.Dtos;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.IntegrationTests.Infrastructure;

namespace Qubriq.IntegrationTests.Compliance;

public class ComplianceIntegrationTests : IClassFixture<QubriqWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ComplianceIntegrationTests(QubriqWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateAtRiskEWayBill_RaisesAlertAndAllowsExtension()
    {
        var email = $"comp_{Guid.NewGuid():N}@qubriq.test";
        var reg = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Compliance Dispatcher", email, "StrongPass!123", AppRoles.Dispatcher));
        var auth = await reg.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var sRes = await _client.PostAsJsonAsync("/api/shipments",
            new CreateShipmentRequest("S1", "R1", "r1@qubriq.test", "A", "B", 12.9, 77.5, 13.0, 80.2,
                ShipmentPriority.Standard, DateTime.UtcNow.AddDays(3),
                [new CargoItemRequest("Box", 10, 20, 20, 20, 1, false, true)]));
        var shipment = await sRes.Content.ReadFromJsonAsync<ShipmentDto>();

        var billNo = $"EWB-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var createRes = await _client.PostAsJsonAsync("/api/ewaybills",
            new CreateEWayBillRequest(billNo, shipment!.Id, null, DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(2)));
        createRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var bill = await createRes.Content.ReadFromJsonAsync<EWayBillDto>();
        bill!.Status.Should().Be("AtRisk");

        var extRes = await _client.PostAsJsonAsync($"/api/ewaybills/{bill.Id}/extend",
            new ExtendEWayBillRequest(DateTime.UtcNow.AddDays(5), "Extended due to transit"));
        extRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var extended = await extRes.Content.ReadFromJsonAsync<EWayBillDto>();
        extended!.Status.Should().Be("Valid");
        extended.ExtensionCount.Should().Be(1);
    }
}
