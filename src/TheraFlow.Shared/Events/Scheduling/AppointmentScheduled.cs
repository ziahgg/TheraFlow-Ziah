namespace TheraFlow.Shared.Events.Scheduling;

/// <summary>
/// Published by TheraFlow.Scheduling. Lives in Shared (not the owning module) because domain
/// events are the public integration contract every module is allowed to depend on — unlike a
/// module's entities, application services, or persistence, which stay private to that module.
/// </summary>
public record AppointmentScheduled(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid AppointmentId,
    Guid TherapistId,
    Guid PatientId,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc) : IDomainEvent;
