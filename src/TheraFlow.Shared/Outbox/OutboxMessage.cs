namespace TheraFlow.Shared.Outbox;

/// <summary>
/// Transactional outbox record. Written in the same database transaction as the domain change
/// that raised the event, then relayed to MediatR by a background dispatcher — giving at-least-once
/// delivery of domain events without a two-phase commit against an external broker.
/// </summary>
public class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// CLR full name (namespace + type, no assembly qualification) of the domain event, used to
    /// look up the concrete type in <see cref="DomainEventTypeCatalog"/> when deserializing <see cref="Payload"/>.
    /// </summary>
    public required string Type { get; set; }

    /// <summary>JSON-serialized domain event payload.</summary>
    public required string Payload { get; set; }

    public DateTimeOffset OccurredAt { get; set; }

    /// <summary>Set once the dispatcher has published this message via MediatR; null while pending.</summary>
    public DateTimeOffset? ProcessedAt { get; set; }
}
