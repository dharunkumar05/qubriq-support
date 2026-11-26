namespace Qubriq.Application.Auth.Dtos;

public record RegisterRequest(string FullName, string Email, string Password, string Role);
public record LoginRequest(string Email, string Password);
public record OAuthLoginRequest(string IdToken, string? Role = null);
public record RefreshRequest(string RefreshToken);
public record UpdateUserRoleRequest(string Role);

public record UserDto(Guid Id, string FullName, string Email, string Role, bool IsActive, DateTime CreatedAtUtc);
public record AuthResponse(string AccessToken, string RefreshToken, DateTime ExpiresAtUtc, UserDto User);
public record OAuthProvidersResponse(bool GoogleEnabled, string? GoogleClientId);
