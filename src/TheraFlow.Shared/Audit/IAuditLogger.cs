using TheraFlow.Shared.Security;

namespace TheraFlow.Shared.Audit;

/// <summary>
/// Cross-cutting abstraction any module can call to record access to patient data — this is the
/// *explicit* half of TheraFlow's audit strategy, for actions the automatic EF Core interceptor
/// can't distinguish (reads, and ClinicalNote's fine-grained Sign/Amend actions). See
/// docs/adr/ADR-002-audit-strategy.md for the full split between interceptor and explicit calls.
///
/// Implementations MUST NOT throw — a failure to write an audit entry must never break the
/// operation being audited. Catch and log internally instead.
/// </summary>
public interface IAuditLogger
{
    Task LogAsync(
        AuditAction action,
        string entityType,
        Guid entityId,
        Guid? patientId,
        CurrentUser actingUser,
        string? metadata = null,
        CancellationToken cancellationToken = default);
}
