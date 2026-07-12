using TheraFlow.ClinicalNotes.Projections;
using TheraFlow.Shared.Exceptions;
using TheraFlow.Shared.Security;

namespace TheraFlow.ClinicalNotes.Domain;

public static class ClinicalNoteAuthorization
{
    /// <summary>
    /// BillingStaff is checked first and unconditionally rejected — this is the rule backing
    /// "BillingStaff must NEVER be able to read note Content through any endpoint." Even a user
    /// who somehow holds both Therapist and BillingStaff roles is still denied.
    /// </summary>
    public static void EnsureCanReadContent(CurrentUser currentUser, TherapistDirectoryEntry? actingTherapist, Guid noteTherapistId)
    {
        if (currentUser.IsInRole(Roles.BillingStaff))
        {
            throw new ForbiddenException("BillingStaff may never read clinical note content.");
        }

        if (currentUser.IsInRole(Roles.Admin))
        {
            return;
        }

        if (!currentUser.IsInRole(Roles.Therapist) || actingTherapist is null || actingTherapist.TherapistId != noteTherapistId)
        {
            throw new ForbiddenException("Therapists may only read their own patients' clinical notes.");
        }
    }

    /// <summary>
    /// Unlike reads, there is no Admin bypass here: only the therapist who owns a note may create,
    /// edit, sign, or amend it. Admin's role for clinical notes is oversight (read), not authorship.
    /// </summary>
    public static void EnsureIsOwningTherapist(CurrentUser currentUser, TherapistDirectoryEntry? actingTherapist, Guid noteTherapistId)
    {
        if (!currentUser.IsInRole(Roles.Therapist) || actingTherapist is null || actingTherapist.TherapistId != noteTherapistId)
        {
            throw new ForbiddenException("Only the owning therapist may modify this clinical note.");
        }
    }
}
