using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraFlow.Scheduling.Domain;

namespace TheraFlow.Scheduling.Persistence;

public class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("patients", "scheduling");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.FullName).IsRequired().HasMaxLength(200);
        builder.Property(p => p.Email).IsRequired().HasMaxLength(320);
        builder.Property(p => p.Phone).HasMaxLength(30);
        builder.HasIndex(p => p.AssignedTherapistId);
    }
}
