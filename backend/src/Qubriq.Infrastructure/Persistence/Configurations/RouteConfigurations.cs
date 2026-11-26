using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubriq.Domain.Entities.Routing;

namespace Qubriq.Infrastructure.Persistence.Configurations;

public class RoutePlanConfiguration : IEntityTypeConfiguration<RoutePlan>
{
    public void Configure(EntityTypeBuilder<RoutePlan> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.ProviderName).HasMaxLength(60).IsRequired();
        builder.HasMany(r => r.Stops).WithOne(s => s.RoutePlan).HasForeignKey(s => s.RoutePlanId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class RouteStopConfiguration : IEntityTypeConfiguration<RouteStop>
{
    public void Configure(EntityTypeBuilder<RouteStop> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.LocationName).HasMaxLength(250).IsRequired();
        builder.Property(s => s.StopType).HasMaxLength(20).IsRequired();
    }
}
