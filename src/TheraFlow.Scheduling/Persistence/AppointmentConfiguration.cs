using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraFlow.Scheduling.Domain;

namespace TheraFlow.Scheduling.Persistence;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("appointments", "scheduling");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.CancellationReason).HasMaxLength(500);
        builder.HasIndex(a => new { a.TherapistId, a.StartUtc });
        builder.HasIndex(a => a.PatientId);
    }
}
