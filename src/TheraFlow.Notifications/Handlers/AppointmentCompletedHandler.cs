using MediatR;
using Microsoft.Extensions.Logging;
using TheraFlow.Shared.Events.Scheduling;

namespace TheraFlow.Notifications.Handlers;

/// <summary>Simulates sending a follow-up reminder after a session. See the module README for
/// where a real email provider would plug in.</summary>
public class AppointmentCompletedHandler(ILogger<AppointmentCompletedHandler> logger) : INotificationHandler<AppointmentCompleted>
{
    public Task Handle(AppointmentCompleted notification, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[NOTIFICATION] Follow-up reminder — appointmentId={AppointmentId} patientId={PatientId} " +
            "therapistId={TherapistId}",
            notification.AppointmentId, notification.PatientId, notification.TherapistId);

        return Task.CompletedTask;
    }
}
