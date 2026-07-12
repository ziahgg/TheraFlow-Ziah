using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TheraFlow.Billing.Application;
using TheraFlow.Billing.Domain;
using TheraFlow.Shared.Events.Billing;
using TheraFlow.Shared.Events.Scheduling;
using TheraFlow.Shared.Outbox;

namespace TheraFlow.Billing.Consumers;

/// <summary>
/// Scheduling never calls Billing directly — this handler is the entire integration: it reacts to
/// AppointmentCompleted (published by Scheduling, relayed by the outbox dispatcher) and creates a
/// Draft invoice at a fixed configured rate. Idempotent — see
/// <c>TheraFlow.ClinicalNotes.Projections.AppointmentScheduledProjector</c> for why that matters
/// with at-least-once outbox delivery.
/// </summary>
public class AppointmentCompletedHandler(IBillingDbContext db, IOptions<BillingOptions> options)
    : INotificationHandler<AppointmentCompleted>
{
    public async Task Handle(AppointmentCompleted notification, CancellationToken cancellationToken)
    {
        var alreadyInvoiced = await db.Invoices.AnyAsync(i => i.AppointmentId == notification.AppointmentId, cancellationToken);
        if (alreadyInvoiced)
        {
            return;
        }

        var invoice = Invoice.CreateDraft(notification.AppointmentId, notification.PatientId, options.Value.SessionRate);
        db.Invoices.Add(invoice);
        db.OutboxMessages.Add(OutboxMessageFactory.Create(new InvoiceCreated(
            Guid.NewGuid(), DateTimeOffset.UtcNow, invoice.Id, invoice.AppointmentId, invoice.PatientId, invoice.Amount)));
    }
}
