using TheraFlow.Shared.Domain;
using TheraFlow.Shared.Exceptions;

namespace TheraFlow.ClinicalNotes.Domain;

/// <summary>
/// A therapist's session note. Once signed, <see cref="Content"/> is permanently locked — the
/// only way to record a correction after signing is <see cref="AddAmendment"/>, which appends a
/// new, separately-authored <see cref="NoteAmendment"/> and never touches the original text. This
/// mirrors real clinical documentation practice: the original record is never rewritten.
/// </summary>
public class ClinicalNote : BaseEntity
{
    public Guid AppointmentId { get; private set; }

    public Guid TherapistId { get; private set; }

    public Guid PatientId { get; private set; }

    public string Content { get; private set; } = string.Empty;

    public ClinicalNoteStatus Status { get; private set; }

    public DateTimeOffset? SignedAtUtc { get; private set; }

    public Guid? SignedByTherapistId { get; private set; }

    private readonly List<NoteAmendment> _amendments = [];
    public IReadOnlyList<NoteAmendment> Amendments => _amendments.AsReadOnly();

    private ClinicalNote()
    {
    }

    public static ClinicalNote CreateDraft(Guid appointmentId, Guid therapistId, Guid patientId, string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ValidationFailedException("Note content is required.");
        }

        return new ClinicalNote
        {
            AppointmentId = appointmentId,
            TherapistId = therapistId,
            PatientId = patientId,
            Content = content,
            Status = ClinicalNoteStatus.Draft,
        };
    }

    public void UpdateContent(string content)
    {
        EnsureDraft();

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ValidationFailedException("Note content is required.");
        }

        Content = content;
    }

    public void Sign(Guid signingTherapistId)
    {
        EnsureDraft();

        Status = ClinicalNoteStatus.Signed;
        SignedAtUtc = DateTimeOffset.UtcNow;
        SignedByTherapistId = signingTherapistId;
    }

    /// <summary>Appends a correction. Throws unless this note is Signed — a Draft note has no
    /// locked content to amend; you just edit it directly via <see cref="UpdateContent"/>.</summary>
    public NoteAmendment AddAmendment(string content, Guid authorTherapistId, string reason)
    {
        if (Status != ClinicalNoteStatus.Signed)
        {
            throw new ConflictException("Amendments can only be added to a signed note.");
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ValidationFailedException("Amendment content is required.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationFailedException("Amendment reason is required.");
        }

        var amendment = NoteAmendment.Create(Id, content, authorTherapistId, reason);
        _amendments.Add(amendment);
        return amendment;
    }

    private void EnsureDraft()
    {
        if (Status != ClinicalNoteStatus.Draft)
        {
            throw new ConflictException("A signed note is immutable; only a Draft note can be modified.");
        }
    }
}
