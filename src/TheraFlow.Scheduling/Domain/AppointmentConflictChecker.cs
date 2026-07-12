namespace TheraFlow.Scheduling.Domain;

/// <summary>
/// Conflict detection is deliberately blind to Cancelled/NoShow/Completed appointments — a freed
/// or already-resolved slot must not block a new booking, only another live Scheduled appointment
/// can.
/// </summary>
public static class AppointmentConflictChecker
{
    public static bool HasConflict(
        IEnumerable<Appointment> existingAppointments,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        Guid? excludeAppointmentId = null) =>
        existingAppointments
            .Where(a => a.Status == AppointmentStatus.Scheduled && a.Id != excludeAppointmentId)
            .Any(a => a.OverlapsWith(startUtc, endUtc));
}
