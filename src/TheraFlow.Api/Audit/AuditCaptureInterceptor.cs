using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TheraFlow.Api.Extensions;
using TheraFlow.Audit.Domain;
using TheraFlow.Shared.Audit;
using TheraFlow.Shared.Domain;

namespace TheraFlow.Api.Audit;

/// <summary>
/// The automatic half of the audit strategy (see docs/adr/ADR-002-audit-strategy.md): captures
/// Create/Update/Delete on any tracked <see cref="IPatientRelatedEntity"/> without every module
/// having to remember to call <see cref="IAuditLogger"/> itself.
///
/// Registered per-request (Scoped) via <c>AddDbContext</c>'s <c>(sp, options)</c> overload, so
/// each HTTP request gets its own interceptor instance — <see cref="_pendingEntries"/> is safe as
/// an instance field precisely because of that, no cross-request state needed.
///
/// Lives in the Api host, not TheraFlow.Audit, because it needs <see cref="IHttpContextAccessor"/>
/// to know who is making the request — an ASP.NET Core hosting concern the Audit module itself
/// deliberately stays free of (same reason ExceptionHandlingMiddleware lives here too). The Audit
/// module only owns the entity, the DbContext abstraction, and the explicit-call logger.
///
/// Captures in <see cref="SavingChangesAsync"/> (before the real save), persists in
/// <see cref="SavedChangesAsync"/> (after it succeeds) — so a failure writing audit rows can never
/// roll back or throw from the operation being audited, which has already committed by then.
/// </summary>
public class AuditCaptureInterceptor(IHttpContextAccessor httpContextAccessor, ILogger<AuditCaptureInterceptor> logger)
    : SaveChangesInterceptor
{
    private List<AuditEntry>? _pendingEntries;

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        _pendingEntries = eventData.Context is null ? null : BuildEntries(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        var pending = _pendingEntries;
        _pendingEntries = null;

        if (pending is { Count: > 0 } && eventData.Context is not null)
        {
            try
            {
                eventData.Context.Set<AuditEntry>().AddRange(pending);
                await eventData.Context.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                // The audited operation already committed successfully above — an audit-write
                // failure must never surface as a failure of that operation.
                logger.LogError(ex, "Failed to persist {Count} automatic audit entries.", pending.Count);
            }
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    private List<AuditEntry> BuildEntries(DbContext context)
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext?.User.Identity?.IsAuthenticated != true)
        {
            // No request in flight (migrations, IdentitySeeder at startup, the outbox dispatcher's
            // background scope) — nothing to attribute the change to. See ADR-002 for why this is
            // an accepted gap rather than something this interceptor tries to work around.
            return [];
        }

        var currentUser = httpContext.User.ToCurrentUser();
        var userRole = string.Join(",", currentUser.Roles);

        var entries = new List<AuditEntry>();
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is not IPatientRelatedEntity related || entry.Entity is not BaseEntity baseEntity)
            {
                continue;
            }

            var action = entry.State switch
            {
                EntityState.Added => AuditAction.Create,
                EntityState.Modified => AuditAction.Update,
                EntityState.Deleted => AuditAction.Delete,
                _ => (AuditAction?)null,
            };

            if (action is null)
            {
                continue;
            }

            string? metadata = action == AuditAction.Update
                ? JsonSerializer.Serialize(entry.Properties.Where(p => p.IsModified).Select(p => p.Metadata.Name))
                : null;

            entries.Add(AuditEntry.Create(
                currentUser.UserId, userRole, action.Value, entry.Entity.GetType().Name, baseEntity.Id, related.PatientId, metadata));
        }

        return entries;
    }
}
