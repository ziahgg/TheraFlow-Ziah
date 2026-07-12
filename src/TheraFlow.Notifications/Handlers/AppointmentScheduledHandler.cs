using MediatR;
using Microsoft.Extensions.Logging;
using TheraFlow.Shared.Events.Scheduling;

namespace TheraFlow.Notifications.Handlers;

/// <summary>
/// Simulates sending a booking confirmation. See the module README for where a real email
/// provider (SendGrid, SES, etc.) would replace this <see cref="ILogger"/> call.
/// </summary>
public class AppointmentScheduledHandler(ILogger<AppointmentScheduledHandler> logger) : INotificationHandler<AppointmentScheduled>
{
    public Task Handle(AppointmentScheduled notification, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[NOTIFICATION] Booking confirmation — appointmentId={AppointmentId} patientId={PatientId} " +
            "therapistId={TherapistId} start={StartUtc:O}",
            notification.AppointmentId, notification.PatientId, notification.TherapistId, notification.StartUtc);

        return Task.CompletedTask;
    }
}
