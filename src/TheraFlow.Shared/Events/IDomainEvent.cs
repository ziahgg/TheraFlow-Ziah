using MediatR;

namespace TheraFlow.Shared.Events;

/// <summary>
/// Marker interface for cross-module domain events. Implementations are published via MediatR
/// and are the only channel through which modules may observe changes in other modules —
/// direct references between module class libraries are not permitted.
/// </summary>
public interface IDomainEvent : INotification
{
    Guid EventId { get; }

    DateTimeOffset OccurredAt { get; }
}
