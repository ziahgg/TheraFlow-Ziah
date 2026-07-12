using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraFlow.Audit.Domain;

namespace TheraFlow.Audit.Persistence;

public class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("audit_entries", "audit");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.UserRole).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Action).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.EntityType).IsRequired().HasMaxLength(200);

        builder.HasIndex(e => e.PatientId);
        builder.HasIndex(e => e.UserId);
        builder.HasIndex(e => e.TimestampUtc);
        builder.HasIndex(e => e.Action);
    }
}
