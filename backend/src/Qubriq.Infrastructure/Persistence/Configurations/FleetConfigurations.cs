using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubriq.Domain.Entities.Fleet;

namespace Qubriq.Infrastructure.Persistence.Configurations;

public class DriverConfiguration : IEntityTypeConfiguration<Driver>
{
    public void Configure(EntityTypeBuilder<Driver> builder)
    {
        builder.HasKey(d => d.Id);
        builder.Property(d => d.FullName).HasMaxLength(120).IsRequired();
        builder.Property(d => d.LicenseNumber).HasMaxLength(50).IsRequired();
        builder.HasIndex(d => d.LicenseNumber).IsUnique();
        builder.Property(d => d.Phone).HasMaxLength(30).IsRequired();
    }
}

public class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.HasKey(v => v.Id);
        builder.Property(v => v.RegistrationNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(v => v.RegistrationNumber).IsUnique();
        builder.Property(v => v.VehicleType).HasMaxLength(60).IsRequired();
        builder.Property(v => v.Status).HasConversion<string>().HasMaxLength(30);
        builder.Ignore(v => v.CargoVolumeCm3);
        builder.HasOne(v => v.Driver).WithMany().HasForeignKey(v => v.DriverId).OnDelete(DeleteBehavior.SetNull);
    }
}
