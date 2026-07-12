namespace TheraFlow.ClinicalNotes.Application;

/// <summary>
/// What BillingStaff (and anyone else checking "does a note exist for this appointment") is
/// allowed to see — deliberately has no Content property, so it is structurally impossible for a
/// caller of <see cref="ClinicalNoteService.GetMetadataByAppointmentAsync"/> to leak note content.
/// </summary>
public record ClinicalNoteMetadata(bool Exists, Guid? NoteId, string? Status, DateTimeOffset? SignedAtUtc)
{
    public static readonly ClinicalNoteMetadata NotFound = new(false, null, null, null);
}
