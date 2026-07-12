using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraFlow.ClinicalNotes.Projections;

namespace TheraFlow.ClinicalNotes.Persistence;

public class TherapistDirectoryEntryConfiguration : IEntityTypeConfiguration<TherapistDirectoryEntry>
{
    public void Configure(EntityTypeBuilder<TherapistDirectoryEntry> builder)
    {
        builder.ToTable("therapist_directory", "clinical_notes");
        builder.HasKey(t => t.TherapistId);
        builder.HasIndex(t => t.IdentityUserId).IsUnique();
    }
}
