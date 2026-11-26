using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Qubriq.Application.Auth.Interfaces;
using Qubriq.Application.Auth.Validators;
using Qubriq.Infrastructure.Auth;

namespace Qubriq.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IOAuthTokenValidator, GoogleOAuthTokenValidator>();
        services.AddScoped<IAuthService, AuthService>();
        return services;
    }
}
