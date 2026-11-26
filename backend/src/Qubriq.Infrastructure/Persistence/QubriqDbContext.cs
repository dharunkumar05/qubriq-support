using Microsoft.EntityFrameworkCore;
using Qubriq.Domain.Entities.Auth;
using Qubriq.Domain.Entities.Fleet;
using Qubriq.Domain.Entities.Shipments;

namespace Qubriq.Infrastructure.Persistence;

public class QubriqDbContext : DbContext
{
    public QubriqDbContext(DbContextOptions<QubriqDbContext> options) : base(options)
    {
    }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<CargoItem> CargoItems => Set<CargoItem>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Driver> Drivers => Set<Driver>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(QubriqDbContext).Assembly);
    }
}
