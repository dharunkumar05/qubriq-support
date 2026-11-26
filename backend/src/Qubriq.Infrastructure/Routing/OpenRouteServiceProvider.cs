using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Qubriq.Application.Routing.Dtos;
using Qubriq.Application.Routing.Interfaces;
using Qubriq.Domain.Common;

namespace Qubriq.Infrastructure.Routing;

public class OpenRouteServiceProvider : IRoutingProvider
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public OpenRouteServiceProvider(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    public async Task<RoutingProviderResult> CalculateRouteAsync(IReadOnlyList<RouteWaypoint> waypoints, CancellationToken ct = default)
    {
        if (waypoints.Count < 2)
        {
            throw new DomainException("At least 2 waypoints are required to compute a route.", 400);
        }

        var apiKey = Environment.GetEnvironmentVariable("ROUTING_API_KEY")
                     ?? _config["Routing:ApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new DomainException(
                "Routing provider API key (ROUTING_API_KEY) is not configured. Cannot compute external route.",
                503);
        }

        var coordinates = waypoints.Select(w => new[] { w.Longitude, w.Latitude }).ToArray();
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.openrouteservice.org/v2/directions/driving-hgv");
        req.Headers.TryAddWithoutValidation("Authorization", apiKey);
        req.Content = JsonContent.Create(new { coordinates });

        using var res = await _http.SendAsync(req, ct);
        if (!res.IsSuccessStatusCode)
        {
            var body = await res.Content.ReadAsStringAsync(ct);
            throw new DomainException($"OpenRouteService error ({(int)res.StatusCode}): {body}", 502);
        }

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStreamAsync(ct));
        var route = doc.RootElement.GetProperty("routes")[0];
        var summary = route.GetProperty("summary");
        double totalDistKm = Math.Round(summary.GetProperty("distance").GetDouble() / 1000.0, 2);
        double totalDurMin = Math.Round(summary.GetProperty("duration").GetDouble() / 60.0, 1);

        var legs = new List<RouteLegEstimate>();
        if (route.TryGetProperty("segments", out var segments))
        {
            foreach (var seg in segments.EnumerateArray())
            {
                legs.Add(new RouteLegEstimate(
                    Math.Round(seg.GetProperty("distance").GetDouble() / 1000.0, 2),
                    Math.Round(seg.GetProperty("duration").GetDouble() / 60.0, 1)));
            }
        }

        return new RoutingProviderResult("OpenRouteService", totalDistKm, totalDurMin, legs);
    }
}
