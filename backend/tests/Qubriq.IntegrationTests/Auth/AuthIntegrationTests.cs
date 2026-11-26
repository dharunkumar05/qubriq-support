using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Domain.Common;
using Qubriq.IntegrationTests.Infrastructure;

namespace Qubriq.IntegrationTests.Auth;

public class AuthIntegrationTests : IClassFixture<QubriqWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthIntegrationTests(QubriqWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthy()
    {
        var res = await _client.GetAsync("/health");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task RegisterLoginRefreshAndProfile_WorksEndToEnd()
    {
        var email = $"dispatcher_{Guid.NewGuid():N}@qubriq.test";
        var registerRes = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Test Dispatcher", email, "StrongPass!123", AppRoles.Dispatcher));

        registerRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var auth = await registerRes.Content.ReadFromJsonAsync<AuthResponse>();
        auth.Should().NotBeNull();
        auth!.User.Email.Should().Be(email);
        auth.User.Role.Should().Be(AppRoles.Dispatcher);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var meRes = await _client.GetAsync("/api/auth/me");
        meRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var usersForbiddenRes = await _client.GetAsync("/api/users");
        usersForbiddenRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var refreshRes = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken));
        refreshRes.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
