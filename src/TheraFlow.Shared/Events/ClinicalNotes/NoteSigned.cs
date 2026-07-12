namespace TheraFlow.Shared.Events.ClinicalNotes;

/// <summary>
/// Published by TheraFlow.ClinicalNotes when a note transitions from Draft to Signed. Deliberately
/// carries no note <c>Content</c> — clinical text is sensitive and this event may be read by
/// modules (Audit, Notifications) that have no business reading it; only identifiers and metadata
/// travel on the bus.
/// </summary>
public record NoteSigned(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid ClinicalNoteId,
    Guid AppointmentId,
    Guid TherapistId,
    Guid PatientId,
    DateTimeOffset SignedAtUtc) : IDomainEvent;
