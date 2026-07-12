using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraFlow.ClinicalNotes.Domain;

namespace TheraFlow.ClinicalNotes.Persistence;

public class ClinicalNoteConfiguration : IEntityTypeConfiguration<ClinicalNote>
{
    public void Configure(EntityTypeBuilder<ClinicalNote> builder)
    {
        builder.ToTable("notes", "clinical_notes");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Content).IsRequired();
        builder.Property(n => n.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(n => n.AppointmentId);
        builder.HasIndex(n => n.TherapistId);

        builder.HasMany(n => n.Amendments)
            .WithOne()
            .HasForeignKey(a => a.ClinicalNoteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(n => n.Amendments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
