using Microsoft.EntityFrameworkCore;
using TheraFlow.Scheduling.Domain;
using TheraFlow.Shared.Security;

namespace TheraFlow.Scheduling.Application;

/// <summary>
/// Resolves the <see cref="Therapist"/> profile (if any) for the current caller. Shared by every
/// application service in this module that needs to run <see cref="SchedulingAuthorization"/>.
/// </summary>
public class ActingTherapistResolver(ISchedulingDbContext db)
{
    public Task<Therapist?> FindAsync(CurrentUser currentUser, CancellationToken cancellationToken = default) =>
        db.Therapists.FirstOrDefaultAsync(t => t.IdentityUserId == currentUser.UserId, cancellationToken);
}
