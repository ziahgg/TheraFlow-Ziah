using System.Text.Json;
using TheraFlow.Shared.Events;

namespace TheraFlow.Shared.Outbox;

/// <summary>
/// Serializes a domain event into the row an application service adds to the same DbContext
/// (and therefore the same transaction) as the entity change that raised it.
/// </summary>
public static class OutboxMessageFactory
{
    public static OutboxMessage Create(IDomainEvent domainEvent) => new()
    {
        Id = domainEvent.EventId,
        Type = domainEvent.GetType().FullName!,
        Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
        OccurredAt = domainEvent.OccurredAt,
    };
}
