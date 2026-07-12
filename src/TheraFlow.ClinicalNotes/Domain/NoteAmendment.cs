using TheraFlow.Shared.Domain;

namespace TheraFlow.ClinicalNotes.Domain;

/// <summary>
/// An append-only correction to a signed note. The constructor is internal — the only way to
/// create one is <see cref="ClinicalNote.AddAmendment"/>, which enforces that amendments may only
/// be attached to a Signed note. <see cref="BaseEntity.CreatedAt"/> serves as this amendment's
/// creation timestamp; there is no separate CreatedAtUtc property.
/// </summary>
public class NoteAmendment : BaseEntity
{
    public Guid ClinicalNoteId { get; private set; }

    public string Content { get; private set; } = string.Empty;

    public Guid CreatedByTherapistId { get; private set; }

    public string Reason { get; private set; } = string.Empty;

    private NoteAmendment()
    {
    }

    internal static NoteAmendment Create(Guid clinicalNoteId, string content, Guid createdByTherapistId, string reason) => new()
    {
        ClinicalNoteId = clinicalNoteId,
        Content = content,
        CreatedByTherapistId = createdByTherapistId,
        Reason = reason,
    };
}
