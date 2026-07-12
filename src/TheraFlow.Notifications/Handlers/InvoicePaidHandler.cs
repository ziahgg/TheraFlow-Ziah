using MediatR;
using Microsoft.Extensions.Logging;
using TheraFlow.Shared.Events.Billing;

namespace TheraFlow.Notifications.Handlers;

/// <summary>Simulates sending a payment receipt. See the module README for where a real email
/// provider would plug in.</summary>
public class InvoicePaidHandler(ILogger<InvoicePaidHandler> logger) : INotificationHandler<InvoicePaid>
{
    public Task Handle(InvoicePaid notification, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[NOTIFICATION] Payment receipt — invoiceId={InvoiceId} appointmentId={AppointmentId} " +
            "patientId={PatientId} amount=${Amount:F2} paidAt={PaidAtUtc:O}",
            notification.InvoiceId, notification.AppointmentId, notification.PatientId, notification.Amount, notification.PaidAtUtc);

        return Task.CompletedTask;
    }
}
