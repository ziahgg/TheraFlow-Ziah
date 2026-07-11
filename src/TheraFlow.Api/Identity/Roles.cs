namespace TheraFlow.Api.Identity;

/// <summary>
/// The three roles recognized across TheraFlow. Therapist sees only their own patients/notes,
/// Admin sees everything, BillingStaff sees billing data but never clinical note content.
/// </summary>
public static class Roles
{
    public const string Therapist = "Therapist";
    public const string Admin = "Admin";
    public const string BillingStaff = "BillingStaff";

    public static readonly IReadOnlyList<string> All = [Therapist, Admin, BillingStaff];
}
