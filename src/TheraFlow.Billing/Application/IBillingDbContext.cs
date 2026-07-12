using Microsoft.EntityFrameworkCore;
using TheraFlow.Billing.Domain;
using TheraFlow.Shared.Outbox;

namespace TheraFlow.Billing.Application;

/// <summary>
/// The narrow slice of the physical database this module needs. Implemented by
/// <c>TheraFlow.Api.Data.AppDbContext</c> — see <c>TheraFlow.Scheduling.Application.ISchedulingDbContext</c>
/// for why modules depend on this abstraction rather than a concrete EF Core DbContext.
/// </summary>
public interface IBillingDbContext
{
    DbSet<Invoice> Invoices { get; }

    DbSet<PaymentRecord> Payments { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
