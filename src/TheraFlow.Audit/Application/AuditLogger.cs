using Microsoft.Extensions.Logging;
using TheraFlow.Audit.Domain;
using TheraFlow.Shared.Audit;
using TheraFlow.Shared.Security;

namespace TheraFlow.Audit.Application;

/// <summary>
/// The explicit-call half of the audit strategy (see docs/adr/ADR-002-audit-strategy.md) — used by
/// module application services for reads and for ClinicalNote's fine-grained Sign/Amend actions,
/// which the automatic EF Core interceptor can't distinguish from a generic Update.
///
/// Writes to the audit table and mirrors to <see cref="ILogger"/> for local visibility. Per the
/// <see cref="IAuditLogger"/> contract, a failure here is caught and logged, never thrown — the
/// operation being audited must succeed or fail on its own merits, independent of whether the
/// audit trail could be written.
/// </summary>
public class AuditLogger(IAuditDbContext db, ILogger<AuditLogger> logger) : IAuditLogger
{
    public async Task LogAsync(
        AuditAction action, string entityType, Guid entityId, Guid? patientId, CurrentUser actingUser,
        string? metadata = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var entry = AuditEntry.Create(
                actingUser.UserId, string.Join(",", actingUser.Roles), action, entityType, entityId, patientId, metadata);

            db.AuditEntries.Add(entry);
            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "[AUDIT] action={Action} entityType={EntityType} entityId={EntityId} patientId={PatientId} userId={UserId}",
                action, entityType, entityId, patientId, actingUser.UserId);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex, "Failed to write audit entry for action={Action} entityType={EntityType} entityId={EntityId}; " +
                    "the audited operation is not affected by this failure.",
                action, entityType, entityId);
        }
    }
}
