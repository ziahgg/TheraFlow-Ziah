using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraFlow.Scheduling.Domain;

namespace TheraFlow.Scheduling.Persistence;

public class TherapistConfiguration : IEntityTypeConfiguration<Therapist>
{
    public void Configure(EntityTypeBuilder<Therapist> builder)
    {
        builder.ToTable("therapists", "scheduling");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.FullName).IsRequired().HasMaxLength(200);
        builder.Property(t => t.LicenseNumber).IsRequired().HasMaxLength(100);
        builder.HasIndex(t => t.IdentityUserId).IsUnique();
    }
}
