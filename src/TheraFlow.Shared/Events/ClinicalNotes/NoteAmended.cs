namespace TheraFlow.Shared.Events.ClinicalNotes;

/// <summary>
/// Published by TheraFlow.ClinicalNotes when an amendment is appended to a signed note. See
/// <see cref="NoteSigned"/> for why this carries no amendment <c>Content</c> or <c>Reason</c>.
/// </summary>
public record NoteAmended(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid ClinicalNoteId,
    Guid AmendmentId,
    Guid TherapistId,
    Guid PatientId) : IDomainEvent;
