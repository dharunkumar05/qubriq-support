using DotNetEnv;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Qubriq.Infrastructure.Persistence;

namespace Qubriq.IntegrationTests.Infrastructure;

public class QubriqWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Env.TraversePath().Load();
        Environment.SetEnvironmentVariable("MYSQL_DATABASE", Environment.GetEnvironmentVariable("MYSQL_TEST_DATABASE") ?? "qubriq_test");
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("JWT_SIGNING_KEY")))
        {
            Environment.SetEnvironmentVariable("JWT_SIGNING_KEY", "IntegrationTestSecretKeyAtLeast32CharsLong!");
        }
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("QUBRIQ_ADMIN_EMAIL")))
        {
            Environment.SetEnvironmentVariable("QUBRIQ_ADMIN_EMAIL", "admin@qubriq.local");
            Environment.SetEnvironmentVariable("QUBRIQ_ADMIN_PASSWORD", "QubriqAdmin@2026!");
        }

        builder.UseEnvironment("Development");
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QubriqDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }
}
