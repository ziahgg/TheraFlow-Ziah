using Microsoft.EntityFrameworkCore;
using TheraFlow.Billing.Domain;
using TheraFlow.Shared.Events.Billing;
using TheraFlow.Shared.Exceptions;
using TheraFlow.Shared.Outbox;

namespace TheraFlow.Billing.Application;

/// <summary>
/// Unlike Scheduling/ClinicalNotes, billing data has no per-therapist ownership scoping — access
/// is gated purely by role (BillingStaff/Admin) at the API layer, so this service has no
/// equivalent of an ActingTherapistResolver.
/// </summary>
public class BillingService(IBillingDbContext db)
{
    public async Task<IReadOnlyList<Invoice>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Invoices.Include(i => i.Payments).OrderByDescending(i => i.CreatedAt).ToListAsync(cancellationToken);

    public async Task<Invoice> GetAsync(Guid invoiceId, CancellationToken cancellationToken = default) =>
        await db.Invoices.Include(i => i.Payments).FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken)
            ?? throw new NotFoundException($"Invoice '{invoiceId}' not found.");

    public async Task<Invoice> SubmitAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var invoice = await GetAsync(invoiceId, cancellationToken);
        invoice.Submit();
        await db.SaveChangesAsync(cancellationToken);
        return invoice;
    }

    public async Task<Invoice> MarkOverdueAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var invoice = await GetAsync(invoiceId, cancellationToken);
        invoice.MarkOverdue();
        await db.SaveChangesAsync(cancellationToken);
        return invoice;
    }

    public async Task<Invoice> RecordPaymentAsync(
        Guid invoiceId, decimal amount, PaymentMethod method, CancellationToken cancellationToken = default)
    {
        var invoice = await GetAsync(invoiceId, cancellationToken);
        var payment = invoice.RecordPayment(amount, method);
        db.Payments.Add(payment);

        if (invoice.Status == InvoiceStatus.Paid)
        {
            db.OutboxMessages.Add(OutboxMessageFactory.Create(new InvoicePaid(
                Guid.NewGuid(), DateTimeOffset.UtcNow, invoice.Id, invoice.AppointmentId, invoice.PatientId,
                invoice.Amount, invoice.PaidAtUtc!.Value)));
        }

        await db.SaveChangesAsync(cancellationToken);
        return invoice;
    }
}
