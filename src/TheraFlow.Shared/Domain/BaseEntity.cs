namespace TheraFlow.Shared.Domain;

/// <summary>
/// Base type for entities owned by a module's own DbContext schema area.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
