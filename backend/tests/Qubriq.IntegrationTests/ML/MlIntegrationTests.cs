using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Application.ML.Dtos;
using Qubriq.Domain.Common;
using Qubriq.IntegrationTests.Infrastructure;

namespace Qubriq.IntegrationTests.ML;

public class MlIntegrationTests : IClassFixture<QubriqWebApplicationFactory>
{
    private readonly HttpClient _client;

    public MlIntegrationTests(QubriqWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PredictDelay_ReturnsInsufficientData_WhenNoHistoryExists()
    {
        var email = $"ml_{Guid.NewGuid():N}@qubriq.test";
        var reg = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("ML Dispatcher", email, "StrongPass!123", AppRoles.Dispatcher));
        var auth = await reg.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var res = await _client.PostAsJsonAsync("/api/ml/predict/delay",
            new PredictDelayRequest(500, 2.5, 1, 300, 12));
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var pred = await res.Content.ReadFromJsonAsync<PredictionResponse>();
        pred!.Status.Should().Be("insufficient_data");
    }
}
