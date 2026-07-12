using MediatR;
using Microsoft.EntityFrameworkCore;
using TheraFlow.ClinicalNotes.Application;
using TheraFlow.Shared.Events.Scheduling;

namespace TheraFlow.ClinicalNotes.Projections;

/// <summary>
/// Idempotent by design: the outbox dispatcher delivers at-least-once, so a redelivered event
/// (e.g. after a transient failure between Publish succeeding and the dispatcher's own
/// SaveChangesAsync) must not throw on a duplicate insert.
/// </summary>
public class TherapistProfileCreatedProjector(IClinicalNotesDbContext db) : INotificationHandler<TherapistProfileCreated>
{
    public async Task Handle(TherapistProfileCreated notification, CancellationToken cancellationToken)
    {
        var exists = await db.TherapistDirectoryEntries
            .AnyAsync(t => t.TherapistId == notification.TherapistId, cancellationToken);

        if (exists)
        {
            return;
        }

        db.TherapistDirectoryEntries.Add(new TherapistDirectoryEntry
        {
            TherapistId = notification.TherapistId,
            IdentityUserId = notification.IdentityUserId,
        });
    }
}
