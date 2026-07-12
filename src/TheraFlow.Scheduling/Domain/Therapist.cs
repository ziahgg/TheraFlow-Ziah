using TheraFlow.Shared.Domain;

namespace TheraFlow.Scheduling.Domain;

public class Therapist : BaseEntity
{
    public required string FullName { get; set; }

    public required string LicenseNumber { get; set; }

    /// <summary>
    /// Logical foreign key to ASP.NET Core Identity's AspNetUsers.Id. No EF navigation property —
    /// Identity is owned by the Api host, and this module never references the host.
    /// </summary>
    public required Guid IdentityUserId { get; set; }
}
