namespace TheraFlow.Shared.Events.Billing;

/// <summary>Published by TheraFlow.Billing when recorded payments reach an invoice's full
/// amount.</summary>
public record InvoicePaid(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid InvoiceId,
    Guid AppointmentId,
    Guid PatientId,
    decimal Amount,
    DateTimeOffset PaidAtUtc) : IDomainEvent;
