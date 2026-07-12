namespace TheraFlow.ClinicalNotes.Projections;

/// <summary>
/// Local read-model projection of "which Identity user is this Therapist," built from
/// TheraFlow.Scheduling's <c>TherapistProfileCreated</c> event. ClinicalNotes needs this to
/// resolve the current caller to a therapist for authorship/ownership checks, without a
/// compile-time reference to Scheduling's own Therapist entity or database schema.
/// </summary>
public class TherapistDirectoryEntry
{
    /// <summary>Same value as Scheduling's Therapist.Id — not a foreign key EF understands
    /// across schemas, just a correlated identifier.</summary>
    public Guid TherapistId { get; set; }

    public Guid IdentityUserId { get; set; }
}
