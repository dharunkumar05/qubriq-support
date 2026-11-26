using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Application.Auth.Interfaces;
using Qubriq.Application.Auth.Validators;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Auth;
using Qubriq.Infrastructure.Auth;
using Qubriq.Infrastructure.Persistence;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

namespace Qubriq.UnitTests.Auth;

public class AuthServiceTests
{
    [Fact]
    public async Task GoogleOAuthValidator_Throws503_WhenClientIdNotConfigured()
    {
        Environment.SetEnvironmentVariable("OAUTH_GOOGLE_CLIENT_ID", null);
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var validator = new GoogleOAuthTokenValidator(config);

        var act = () => validator.ValidateAsync("google", "fake-token");
        var ex = await act.Should().ThrowAsync<DomainException>();
        ex.Which.StatusCode.Should().Be(503);
    }

    [Fact]
    public void JwtTokenGenerator_GeneratesValidJwtForUser()
    {
        Environment.SetEnvironmentVariable("JWT_SIGNING_KEY", "UnitTestSuperSecretKeyAtLeast32CharactersLong!");
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var generator = new JwtTokenGenerator(config);

        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Unit Tester",
            Email = "unit@qubriq.local",
            Role = new Role { Name = AppRoles.Dispatcher }
        };

        var (token, expires) = generator.GenerateAccessToken(user);
        token.Should().NotBeNullOrWhiteSpace();
        expires.Should().BeAfter(DateTime.UtcNow);
    }
}
