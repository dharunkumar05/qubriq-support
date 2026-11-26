using Microsoft.EntityFrameworkCore;
using Qubriq.Domain.Entities.Auth;
using Qubriq.Domain.Entities.Compliance;
using Qubriq.Domain.Entities.Delivery;
using Qubriq.Domain.Entities.Disruptions;
using Qubriq.Domain.Entities.Fleet;
using Qubriq.Domain.Entities.LoadPlanning;
using Qubriq.Domain.Entities.ML;
using Qubriq.Domain.Entities.Routing;
using Qubriq.Domain.Entities.Shipments;
using Qubriq.Domain.Entities.Tracking;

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
    public DbSet<LoadPlan> LoadPlans => Set<LoadPlan>();
    public DbSet<LoadPlacement> LoadPlacements => Set<LoadPlacement>();
    public DbSet<UnplacedLoadItem> UnplacedLoadItems => Set<UnplacedLoadItem>();
    public DbSet<RoutePlan> RoutePlans => Set<RoutePlan>();
    public DbSet<RouteStop> RouteStops => Set<RouteStop>();
    public DbSet<EWayBill> EWayBills => Set<EWayBill>();
    public DbSet<ComplianceAlert> ComplianceAlerts => Set<ComplianceAlert>();
    public DbSet<GpsPing> GpsPings => Set<GpsPing>();
    public DbSet<ShipmentTimelineEvent> ShipmentTimelineEvents => Set<ShipmentTimelineEvent>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<DeliveryConfirmation> DeliveryConfirmations => Set<DeliveryConfirmation>();
    public DbSet<MlModelVersion> MlModelVersions => Set<MlModelVersion>();
    public DbSet<Hub> Hubs => Set<Hub>();
    public DbSet<NetworkEdge> NetworkEdges => Set<NetworkEdge>();
    public DbSet<DisruptionEvent> DisruptionEvents => Set<DisruptionEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(QubriqDbContext).Assembly);
    }
}
