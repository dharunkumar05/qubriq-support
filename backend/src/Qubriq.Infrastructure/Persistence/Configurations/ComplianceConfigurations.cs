using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubriq.Domain.Entities.Compliance;

namespace Qubriq.Infrastructure.Persistence.Configurations;

public class EWayBillConfiguration : IEntityTypeConfiguration<EWayBill>
{
    public void Configure(EntityTypeBuilder<EWayBill> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.BillNumber).HasMaxLength(50).IsRequired();
        builder.HasIndex(e => e.BillNumber).IsUnique();
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(e => e.LastExtensionReason).HasMaxLength(250);
        builder.HasMany(e => e.Alerts).WithOne(a => a.EWayBill).HasForeignKey(a => a.EWayBillId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ComplianceAlertConfiguration : IEntityTypeConfiguration<ComplianceAlert>
{
    public void Configure(EntityTypeBuilder<ComplianceAlert> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Severity).HasMaxLength(30).IsRequired();
        builder.Property(a => a.Message).HasMaxLength(300).IsRequired();
    }
}
