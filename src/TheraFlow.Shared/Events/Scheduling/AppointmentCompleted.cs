namespace TheraFlow.Shared.Events.Scheduling;

/// <summary>Published by TheraFlow.Scheduling. See <see cref="AppointmentScheduled"/> for why
/// event contracts live in Shared rather than the owning module.</summary>
public record AppointmentCompleted(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid AppointmentId,
    Guid TherapistId,
    Guid PatientId,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc) : IDomainEvent;
