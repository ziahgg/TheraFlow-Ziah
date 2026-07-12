using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraFlow.ClinicalNotes.Projections;

namespace TheraFlow.ClinicalNotes.Persistence;

public class AppointmentDirectoryEntryConfiguration : IEntityTypeConfiguration<AppointmentDirectoryEntry>
{
    public void Configure(EntityTypeBuilder<AppointmentDirectoryEntry> builder)
    {
        builder.ToTable("appointment_directory", "clinical_notes");
        builder.HasKey(a => a.AppointmentId);
        builder.HasIndex(a => a.TherapistId);
    }
}
