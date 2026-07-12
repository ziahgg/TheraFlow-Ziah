using Microsoft.EntityFrameworkCore;
using TheraFlow.Audit.Domain;

namespace TheraFlow.Audit.Application;

/// <summary>
/// The narrow slice of the physical database this module needs. Implemented by
/// <c>TheraFlow.Api.Data.AppDbContext</c> — see <c>TheraFlow.Scheduling.Application.ISchedulingDbContext</c>
/// for why modules depend on this abstraction rather than a concrete EF Core DbContext.
/// </summary>
public interface IAuditDbContext
{
    DbSet<AuditEntry> AuditEntries { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
