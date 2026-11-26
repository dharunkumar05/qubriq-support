using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubriq.Domain.Entities.LoadPlanning;

namespace Qubriq.Infrastructure.Persistence.Configurations;

public class LoadPlanConfiguration : IEntityTypeConfiguration<LoadPlan>
{
    public void Configure(EntityTypeBuilder<LoadPlan> builder)
    {
        builder.HasKey(lp => lp.Id);
        builder.HasMany(lp => lp.Placements).WithOne(p => p.LoadPlan).HasForeignKey(p => p.LoadPlanId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(lp => lp.UnplacedItems).WithOne(u => u.LoadPlan).HasForeignKey(u => u.LoadPlanId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class LoadPlacementConfiguration : IEntityTypeConfiguration<LoadPlacement>
{
    public void Configure(EntityTypeBuilder<LoadPlacement> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.ItemDescription).HasMaxLength(150).IsRequired();
        builder.Property(p => p.Orientation).HasMaxLength(30).IsRequired();
    }
}

public class UnplacedLoadItemConfiguration : IEntityTypeConfiguration<UnplacedLoadItem>
{
    public void Configure(EntityTypeBuilder<UnplacedLoadItem> builder)
    {
        builder.HasKey(u => u.Id);
        builder.Property(u => u.ItemDescription).HasMaxLength(150).IsRequired();
        builder.Property(u => u.Reason).HasMaxLength(250).IsRequired();
    }
}
