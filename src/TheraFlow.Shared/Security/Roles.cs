namespace TheraFlow.Shared.Security;

/// <summary>
/// The three roles recognized across TheraFlow. Therapist sees only their own patients/notes,
/// Admin sees everything, BillingStaff sees billing data but never clinical note content.
/// Lives in Shared (not the Api host) because module domain/application layers need the same
/// role names for ownership checks — e.g. Scheduling verifying a Therapist only manages their
/// own patients' appointments.
/// </summary>
public static class Roles
{
    public const string Therapist = "Therapist";
    public const string Admin = "Admin";
    public const string BillingStaff = "BillingStaff";

    public static readonly IReadOnlyList<string> All = [Therapist, Admin, BillingStaff];
}
