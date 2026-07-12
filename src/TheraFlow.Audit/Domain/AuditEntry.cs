using TheraFlow.Shared.Audit;

namespace TheraFlow.Audit.Domain;

/// <summary>
/// An immutable record of one access to (or change of) patient-related data. Unlike most entities
/// in this system, an AuditEntry has no lifecycle — it is written once and never updated or
/// deleted, so it doesn't derive from <c>TheraFlow.Shared.Domain.BaseEntity</c>: its meaningful
/// timestamp is <see cref="TimestampUtc"/>, not a Created/Updated pair.
/// </summary>
public class AuditEntry
{
    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string UserRole { get; private set; } = string.Empty;

    public AuditAction Action { get; private set; }

    public string EntityType { get; private set; } = string.Empty;

    public Guid EntityId { get; private set; }

    public Guid? PatientId { get; private set; }

    public DateTimeOffset TimestampUtc { get; private set; }

    /// <summary>Free-form JSON, e.g. which properties changed on an Update, or whether a
    /// ClinicalNote read returned full content or metadata only. Never contains clinical text or
    /// other patient-identifying free text — only structural/descriptive data.</summary>
    public string? Metadata { get; private set; }

    private AuditEntry()
    {
    }

    public static AuditEntry Create(
        Guid userId, string userRole, AuditAction action, string entityType, Guid entityId, Guid? patientId, string? metadata = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            UserRole = userRole,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            PatientId = patientId,
            TimestampUtc = DateTimeOffset.UtcNow,
            Metadata = metadata,
        };
}
