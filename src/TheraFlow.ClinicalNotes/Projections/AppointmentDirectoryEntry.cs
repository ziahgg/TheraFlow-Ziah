namespace TheraFlow.ClinicalNotes.Projections;

/// <summary>
/// Local read-model projection of "does this appointment exist, and who is it for," built from
/// TheraFlow.Scheduling's <c>AppointmentScheduled</c> event. Lets ClinicalNotes validate "a note
/// can only be created for an appointment that exists and belongs to the same therapist" without
/// querying Scheduling's tables or referencing its types directly.
///
/// This projection is only as fresh as the outbox dispatcher's poll interval (5s) — a note create
/// request made in the same instant an appointment is scheduled can transiently 404 until the
/// event is dispatched. That's an accepted eventual-consistency tradeoff of the event-only
/// cross-module integration this architecture requires.
/// </summary>
public class AppointmentDirectoryEntry
{
    public Guid AppointmentId { get; set; }

    public Guid TherapistId { get; set; }

    public Guid PatientId { get; set; }
}
