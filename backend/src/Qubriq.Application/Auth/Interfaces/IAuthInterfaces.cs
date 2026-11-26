using Qubriq.Application.Auth.Dtos;
using Qubriq.Domain.Entities.Auth;

namespace Qubriq.Application.Auth.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<AuthResponse> OAuthLoginAsync(string provider, OAuthLoginRequest request, CancellationToken ct = default);
    Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default);
    Task<UserDto> GetProfileAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<UserDto>> ListUsersAsync(CancellationToken ct = default);
    Task<UserDto> UpdateUserRoleAsync(Guid userId, UpdateUserRoleRequest request, CancellationToken ct = default);
    OAuthProvidersResponse GetOAuthProviders();
}

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(User user);
    string GenerateRefreshToken();
}

public record OAuthUserInfo(string SubjectId, string Email, string FullName);

public interface IOAuthTokenValidator
{
    Task<OAuthUserInfo> ValidateAsync(string provider, string idToken, CancellationToken ct = default);
    OAuthProvidersResponse GetProviders();
}
