using Microsoft.EntityFrameworkCore;
using TheraFlow.ClinicalNotes.Projections;
using TheraFlow.Shared.Security;

namespace TheraFlow.ClinicalNotes.Application;

/// <summary>
/// Resolves the current caller's <see cref="TherapistDirectoryEntry"/> (if any) from this
/// module's local read-model projection — never from Scheduling's own Therapist table.
/// </summary>
public class ActingTherapistResolver(IClinicalNotesDbContext db)
{
    public Task<TherapistDirectoryEntry?> FindAsync(CurrentUser currentUser, CancellationToken cancellationToken = default) =>
        db.TherapistDirectoryEntries.FirstOrDefaultAsync(t => t.IdentityUserId == currentUser.UserId, cancellationToken);
}
