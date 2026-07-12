using TheraFlow.Shared.Exceptions;
using TheraFlow.Shared.Security;

namespace TheraFlow.Scheduling.Domain;

/// <summary>
/// "A Therapist role user can only manage appointments/patients for their own patients." Admins
/// bypass this check entirely; any other role is rejected outright.
/// </summary>
public static class SchedulingAuthorization
{
    /// <param name="actingTherapist">The <see cref="Therapist"/> record for the current user, if
    /// one exists — null when the current user has no Therapist profile.</param>
    /// <param name="resourceTherapistId">The therapist who owns the resource being accessed.</param>
    public static void EnsureCanManage(CurrentUser currentUser, Therapist? actingTherapist, Guid resourceTherapistId)
    {
        if (currentUser.IsInRole(Roles.Admin))
        {
            return;
        }

        if (!currentUser.IsInRole(Roles.Therapist))
        {
            throw new ForbiddenException("Only Therapist or Admin roles may manage scheduling data.");
        }

        if (actingTherapist is null || actingTherapist.IdentityUserId != currentUser.UserId)
        {
            throw new ForbiddenException("No therapist profile is associated with the current user.");
        }

        if (actingTherapist.Id != resourceTherapistId)
        {
            throw new ForbiddenException("Therapists may only manage their own patients' scheduling data.");
        }
    }
}
