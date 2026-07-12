using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraFlow.Billing.Domain;

namespace TheraFlow.Billing.Persistence;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("invoices", "billing");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Amount).HasColumnType("numeric(10,2)");
        builder.Property(i => i.Status).IsRequired().HasConversion<string>().HasMaxLength(20);

        // At most one invoice per appointment — AppointmentCompletedHandler already enforces this
        // in application code; the unique index backs the same invariant at the database level.
        builder.HasIndex(i => i.AppointmentId).IsUnique();
        builder.HasIndex(i => i.PatientId);

        builder.HasMany(i => i.Payments)
            .WithOne()
            .HasForeignKey(p => p.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(i => i.Payments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
