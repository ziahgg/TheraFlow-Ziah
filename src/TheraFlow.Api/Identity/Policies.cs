namespace TheraFlow.Api.Identity;

public static class Policies
{
    public const string RequireTherapist = nameof(RequireTherapist);
    public const string RequireAdmin = nameof(RequireAdmin);
    public const string RequireBillingStaff = nameof(RequireBillingStaff);

    /// <summary>Role-level gate only. Resource-level ownership (a Therapist may only manage
    /// their own patients) is enforced in the Scheduling application layer, not here.</summary>
    public const string RequireTherapistOrAdmin = nameof(RequireTherapistOrAdmin);

    /// <summary>Billing data has no per-therapist ownership scoping, so this is the whole gate —
    /// no additional application-layer check is needed.</summary>
    public const string RequireBillingStaffOrAdmin = nameof(RequireBillingStaffOrAdmin);
}
