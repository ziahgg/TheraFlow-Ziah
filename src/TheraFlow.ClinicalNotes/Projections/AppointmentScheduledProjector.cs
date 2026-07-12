using MediatR;
using Microsoft.EntityFrameworkCore;
using TheraFlow.ClinicalNotes.Application;
using TheraFlow.Shared.Events.Scheduling;

namespace TheraFlow.ClinicalNotes.Projections;

/// <summary>Idempotent — see <see cref="TherapistProfileCreatedProjector"/>.</summary>
public class AppointmentScheduledProjector(IClinicalNotesDbContext db) : INotificationHandler<AppointmentScheduled>
{
    public async Task Handle(AppointmentScheduled notification, CancellationToken cancellationToken)
    {
        var exists = await db.AppointmentDirectoryEntries
            .AnyAsync(a => a.AppointmentId == notification.AppointmentId, cancellationToken);

        if (exists)
        {
            return;
        }

        db.AppointmentDirectoryEntries.Add(new AppointmentDirectoryEntry
        {
            AppointmentId = notification.AppointmentId,
            TherapistId = notification.TherapistId,
            PatientId = notification.PatientId,
        });
    }
}
