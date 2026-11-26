using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Application.Auth.Interfaces;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Auth;
using Qubriq.Infrastructure.Persistence;

namespace Qubriq.Infrastructure.Auth;

public class AuthService : IAuthService
{
    private readonly QubriqDbContext _db;
    private readonly IJwtTokenGenerator _jwt;
    private readonly IOAuthTokenValidator _oauth;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<OAuthLoginRequest> _oauthValidator;

    public AuthService(
        QubriqDbContext db,
        IJwtTokenGenerator jwt,
        IOAuthTokenValidator oauth,
        IValidator<RegisterRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        IValidator<OAuthLoginRequest> oauthValidator)
    {
        _db = db;
        _jwt = jwt;
        _oauth = oauth;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _oauthValidator = oauthValidator;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        await _registerValidator.ValidateAndThrowAsync(request, ct);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == normalizedEmail, ct))
        {
            throw new DomainException("An account with this email already exists.", 409);
        }

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == request.Role, ct)
                   ?? throw new DomainException($"Role '{request.Role}' does not exist.", 400);

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            RoleId = role.Id,
            Role = role,
            IsActive = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        return await IssueTokensAsync(user, ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await _loginValidator.ValidateAndThrowAsync(request, ct);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        if (user == null || string.IsNullOrEmpty(user.PasswordHash) ||
            !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new DomainException("Invalid email or password.", 401);
        }

        if (!user.IsActive)
        {
            throw new DomainException("User account is disabled.", 403);
        }

        return await IssueTokensAsync(user, ct);
    }

    public async Task<AuthResponse> OAuthLoginAsync(string provider, OAuthLoginRequest request, CancellationToken ct = default)
    {
        await _oauthValidator.ValidateAndThrowAsync(request, ct);
        var info = await _oauth.ValidateAsync(provider, request.IdToken, ct);

        var normalizedEmail = info.Email.Trim().ToLowerInvariant();
        var external = await _db.ExternalLogins
            .Include(e => e.User)
            .ThenInclude(u => u.Role)
            .FirstOrDefaultAsync(e => e.Provider == provider.ToLowerInvariant() && e.ProviderSubjectId == info.SubjectId, ct);

        User? user = external?.User;
        if (user == null)
        {
            user = await _db.Users.Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

            if (user == null)
            {
                var requestedRole = request.Role;
                if (string.IsNullOrWhiteSpace(requestedRole) ||
                    requestedRole == AppRoles.Admin ||
                    !AppRoles.All.Contains(requestedRole))
                {
                    requestedRole = AppRoles.BookingCustomer;
                }

                var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == requestedRole, ct)
                           ?? throw new DomainException($"Role '{requestedRole}' not found.", 400);

                user = new User
                {
                    FullName = info.FullName,
                    Email = normalizedEmail,
                    RoleId = role.Id,
                    Role = role,
                    IsActive = true
                };
                _db.Users.Add(user);
            }

            _db.ExternalLogins.Add(new ExternalLogin
            {
                User = user,
                Provider = provider.ToLowerInvariant(),
                ProviderSubjectId = info.SubjectId
            });
            await _db.SaveChangesAsync(ct);
        }

        if (!user.IsActive)
        {
            throw new DomainException("User account is disabled.", 403);
        }

        return await IssueTokensAsync(user, ct);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        var existing = await _db.RefreshTokens
            .Include(t => t.User)
            .ThenInclude(u => u.Role)
            .FirstOrDefaultAsync(t => t.Token == request.RefreshToken, ct);

        if (existing == null || !existing.IsActive)
        {
            throw new DomainException("Invalid or expired refresh token.", 401);
        }

        existing.RevokedAtUtc = DateTime.UtcNow;
        return await IssueTokensAsync(existing.User, ct);
    }

    public async Task<UserDto> GetProfileAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _db.Users.Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new DomainException("User not found.", 404);

        return ToDto(user);
    }

    public async Task<IReadOnlyList<UserDto>> ListUsersAsync(CancellationToken ct = default)
    {
        var users = await _db.Users.Include(u => u.Role)
            .OrderBy(u => u.CreatedAtUtc)
            .ToListAsync(ct);

        return users.Select(ToDto).ToList();
    }

    public async Task<UserDto> UpdateUserRoleAsync(Guid userId, UpdateUserRoleRequest request, CancellationToken ct = default)
    {
        if (!AppRoles.All.Contains(request.Role))
        {
            throw new DomainException($"Invalid role '{request.Role}'.", 400);
        }

        var user = await _db.Users.Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new DomainException("User not found.", 404);

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == request.Role, ct)
                   ?? throw new DomainException($"Role '{request.Role}' not found.", 400);

        user.RoleId = role.Id;
        user.Role = role;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return ToDto(user);
    }

    public OAuthProvidersResponse GetOAuthProviders() => _oauth.GetProviders();

    private async Task<AuthResponse> IssueTokensAsync(User user, CancellationToken ct)
    {
        var (accessToken, expiresAtUtc) = _jwt.GenerateAccessToken(user);
        var refreshTokenValue = _jwt.GenerateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            Token = refreshTokenValue,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
        });
        await _db.SaveChangesAsync(ct);

        return new AuthResponse(accessToken, refreshTokenValue, expiresAtUtc, ToDto(user));
    }

    private static UserDto ToDto(User u) =>
        new(u.Id, u.FullName, u.Email, u.Role.Name, u.IsActive, u.CreatedAtUtc);
}
