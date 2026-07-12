using Microsoft.EntityFrameworkCore;
using TheraFlow.Audit.Domain;

namespace TheraFlow.Audit.Application;

public class AuditQueryService(IAuditDbContext db)
{
    /// <summary>Hard cap so an unfiltered query can't return an unbounded result set — this is an
    /// operational safeguard, not a business rule; callers needing more should narrow the filter.</summary>
    private const int MaxResults = 500;

    public async Task<IReadOnlyList<AuditEntry>> QueryAsync(AuditQueryFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.AuditEntries.AsNoTracking().AsQueryable();

        if (filter.PatientId is { } patientId)
        {
            query = query.Where(e => e.PatientId == patientId);
        }

        if (filter.UserId is { } userId)
        {
            query = query.Where(e => e.UserId == userId);
        }

        if (filter.FromUtc is { } fromUtc)
        {
            query = query.Where(e => e.TimestampUtc >= fromUtc);
        }

        if (filter.ToUtc is { } toUtc)
        {
            query = query.Where(e => e.TimestampUtc <= toUtc);
        }

        if (filter.Action is { } action)
        {
            query = query.Where(e => e.Action == action);
        }

        return await query
            .OrderByDescending(e => e.TimestampUtc)
            .Take(MaxResults)
            .ToListAsync(cancellationToken);
    }
}
