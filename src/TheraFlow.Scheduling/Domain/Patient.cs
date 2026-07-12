using TheraFlow.Shared.Audit;
using TheraFlow.Shared.Domain;

namespace TheraFlow.Scheduling.Domain;

public class Patient : BaseEntity, IPatientRelatedEntity
{
    public required string FullName { get; set; }

    public required DateOnly DateOfBirth { get; set; }

    public required string Email { get; set; }

    public string? Phone { get; set; }

    public required Guid AssignedTherapistId { get; set; }

    /// <summary>A patient's own record is, trivially, about that patient.</summary>
    Guid? IPatientRelatedEntity.PatientId => Id;
}
