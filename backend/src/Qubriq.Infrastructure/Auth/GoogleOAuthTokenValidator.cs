using Google.Apis.Auth;
using Microsoft.Extensions.Configuration;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Application.Auth.Interfaces;
using Qubriq.Domain.Common;

namespace Qubriq.Infrastructure.Auth;

public class GoogleOAuthTokenValidator : IOAuthTokenValidator
{
    private readonly IConfiguration _config;

    public GoogleOAuthTokenValidator(IConfiguration config)
    {
        _config = config;
    }

    private string? GetGoogleClientId() =>
        Environment.GetEnvironmentVariable("OAUTH_GOOGLE_CLIENT_ID")
        ?? _config["OAuth:Google:ClientId"];

    public OAuthProvidersResponse GetProviders()
    {
        var clientId = GetGoogleClientId();
        var enabled = !string.IsNullOrWhiteSpace(clientId);
        return new OAuthProvidersResponse(enabled, enabled ? clientId : null);
    }

    public async Task<OAuthUserInfo> ValidateAsync(string provider, string idToken, CancellationToken ct = default)
    {
        if (!string.Equals(provider, "google", StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException($"Unsupported OAuth provider '{provider}'.", 400);
        }

        var clientId = GetGoogleClientId();
        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new DomainException(
                "Google OAuth is not configured on this server. Set OAUTH_GOOGLE_CLIENT_ID.",
                503);
        }

        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { clientId }
            };
            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);
            return new OAuthUserInfo(payload.Subject, payload.Email, payload.Name ?? payload.Email);
        }
        catch (InvalidJwtException ex)
        {
            throw new DomainException($"Invalid Google OAuth token: {ex.Message}", 401);
        }
    }
}
