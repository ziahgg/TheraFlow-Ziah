namespace TheraFlow.Shared.Events.Scheduling;

/// <summary>
/// Published by TheraFlow.Scheduling when a Therapist profile is linked to an Identity user.
/// Lets other modules build a local read-model mapping an Identity user to a Therapist without
/// referencing TheraFlow.Scheduling's types or database schema directly — e.g. ClinicalNotes
/// resolves "which therapist is the current user" from this, not from Scheduling's own tables.
/// </summary>
public record TherapistProfileCreated(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid TherapistId,
    Guid IdentityUserId) : IDomainEvent;
