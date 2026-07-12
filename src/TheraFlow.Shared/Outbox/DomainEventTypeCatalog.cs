using System.Reflection;
using TheraFlow.Shared.Events;

namespace TheraFlow.Shared.Outbox;

/// <summary>
/// Maps an <see cref="OutboxMessage.Type"/> string back to its CLR type so the outbox dispatcher
/// can deserialize a stored payload and hand a concrete <see cref="IDomainEvent"/> to MediatR.
/// Built once at startup from every module assembly the host process has loaded — modules don't
/// need to register their event types manually.
/// </summary>
public class DomainEventTypeCatalog
{
    private readonly IReadOnlyDictionary<string, Type> _typesByName;

    public DomainEventTypeCatalog(IEnumerable<Assembly> assemblies)
    {
        _typesByName = assemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IDomainEvent).IsAssignableFrom(t))
            .ToDictionary(t => t.FullName!, t => t);
    }

    public Type Resolve(string typeName) => _typesByName.TryGetValue(typeName, out var type)
        ? type
        : throw new InvalidOperationException($"No domain event type registered for outbox message type '{typeName}'.");
}
