namespace TheraFlow.Shared.Events.Billing;

/// <summary>Published by TheraFlow.Billing when a Draft invoice is auto-created in response to
/// an AppointmentCompleted event.</summary>
public record InvoiceCreated(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid InvoiceId,
    Guid AppointmentId,
    Guid PatientId,
    decimal Amount) : IDomainEvent;
