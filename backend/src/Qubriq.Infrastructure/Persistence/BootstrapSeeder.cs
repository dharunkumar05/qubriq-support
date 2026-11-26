using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Qubriq.Domain.Common;
using Qubriq.Domain.Entities.Auth;

namespace Qubriq.Infrastructure.Persistence;

public static class BootstrapSeeder
{
    public static async Task SeedAsync(QubriqDbContext db, ILogger logger, CancellationToken ct = default)
    {
        var roleDescriptions = new Dictionary<string, string>
        {
            [AppRoles.Admin] = "Full platform administration, users, roles, and analytics.",
            [AppRoles.Dispatcher] = "Operations, fleet, 3D load optimization, routing, compliance, and disruptions.",
            [AppRoles.BookingCustomer] = "Create and track shipment bookings and view E-Way Bill status.",
            [AppRoles.ShipmentRecipient] = "View incoming shipments, live tracking, and confirm delivery."
        };

        foreach (var (name, description) in roleDescriptions)
        {
            if (!await db.Roles.AnyAsync(r => r.Name == name, ct))
            {
                db.Roles.Add(new Role { Name = name, Description = description });
            }
        }
        await db.SaveChangesAsync(ct);

        // Bootstrap first Admin ONLY from environment variables if no Admin exists
        var adminRole = await db.Roles.FirstAsync(r => r.Name == AppRoles.Admin, ct);
        var hasAdmin = await db.Users.AnyAsync(u => u.RoleId == adminRole.Id, ct);
        if (!hasAdmin)
        {
            var email = Environment.GetEnvironmentVariable("QUBRIQ_ADMIN_EMAIL");
            var password = Environment.GetEnvironmentVariable("QUBRIQ_ADMIN_PASSWORD");
            var fullName = Environment.GetEnvironmentVariable("QUBRIQ_ADMIN_NAME") ?? "Qubriq Admin";

            if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
            {
                db.Users.Add(new User
                {
                    FullName = fullName,
                    Email = email.Trim().ToLowerInvariant(),
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                    RoleId = adminRole.Id,
                    IsActive = true
                });
                await db.SaveChangesAsync(ct);
                logger.LogInformation("Bootstrap Admin created for {Email}", email);
            }
            else
            {
                logger.LogWarning("No Admin user exists and QUBRIQ_ADMIN_EMAIL / QUBRIQ_ADMIN_PASSWORD are not set.");
            }
        }
    }
}
