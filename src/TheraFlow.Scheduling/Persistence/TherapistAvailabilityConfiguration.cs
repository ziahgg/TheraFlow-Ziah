using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraFlow.Scheduling.Domain;

namespace TheraFlow.Scheduling.Persistence;

public class TherapistAvailabilityConfiguration : IEntityTypeConfiguration<TherapistAvailability>
{
    public void Configure(EntityTypeBuilder<TherapistAvailability> builder)
    {
        builder.ToTable("therapist_availabilities", "scheduling");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.DayOfWeek).IsRequired();
        builder.Property(a => a.StartTime).IsRequired();
        builder.Property(a => a.EndTime).IsRequired();
        builder.HasIndex(a => new { a.TherapistId, a.DayOfWeek });
    }
}
