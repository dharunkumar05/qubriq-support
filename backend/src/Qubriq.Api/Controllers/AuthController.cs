using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Application.Auth.Interfaces;

namespace Qubriq.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth)
    {
        _auth = auth;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var result = await _auth.RegisterAsync(request, ct);
        return CreatedAtAction(nameof(Me), result);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        return Ok(await _auth.LoginAsync(request, ct));
    }

    [HttpGet("oauth/providers")]
    public ActionResult<OAuthProvidersResponse> GetOAuthProviders()
    {
        return Ok(_auth.GetOAuthProviders());
    }

    [HttpPost("oauth/{provider}")]
    public async Task<ActionResult<AuthResponse>> OAuthLogin(
        string provider,
        [FromBody] OAuthLoginRequest request,
        CancellationToken ct)
    {
        return Ok(await _auth.OAuthLoginAsync(provider, request, ct));
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        return Ok(await _auth.RefreshAsync(request, ct));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me(CancellationToken ct)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(sub, out var userId))
        {
            return Unauthorized();
        }
        return Ok(await _auth.GetProfileAsync(userId, ct));
    }
}
