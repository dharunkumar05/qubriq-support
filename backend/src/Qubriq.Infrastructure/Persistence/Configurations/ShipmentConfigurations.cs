using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubriq.Domain.Entities.Shipments;

namespace Qubriq.Infrastructure.Persistence.Configurations;

public class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.TrackingCode).HasMaxLength(40).IsRequired();
        builder.HasIndex(s => s.TrackingCode).IsUnique();
        builder.Property(s => s.SenderName).HasMaxLength(120).IsRequired();
        builder.Property(s => s.RecipientName).HasMaxLength(120).IsRequired();
        builder.Property(s => s.RecipientEmail).HasMaxLength(200).IsRequired();
        builder.Property(s => s.PickupLocation).HasMaxLength(250).IsRequired();
        builder.Property(s => s.DropLocation).HasMaxLength(250).IsRequired();
        builder.Property(s => s.Priority).HasConversion<string>().HasMaxLength(30);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(30);
        builder.Ignore(s => s.TotalWeightKg);
        builder.Ignore(s => s.TotalVolumeCm3);
        builder.HasMany(s => s.CargoItems).WithOne(c => c.Shipment).HasForeignKey(c => c.ShipmentId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class CargoItemConfiguration : IEntityTypeConfiguration<CargoItem>
{
    public void Configure(EntityTypeBuilder<CargoItem> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Description).HasMaxLength(150).IsRequired();
    }
}
