using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheraFlow.ClinicalNotes.Domain;

namespace TheraFlow.ClinicalNotes.Persistence;

public class NoteAmendmentConfiguration : IEntityTypeConfiguration<NoteAmendment>
{
    public void Configure(EntityTypeBuilder<NoteAmendment> builder)
    {
        builder.ToTable("note_amendments", "clinical_notes");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Content).IsRequired();
        builder.Property(a => a.Reason).IsRequired().HasMaxLength(500);
    }
}
