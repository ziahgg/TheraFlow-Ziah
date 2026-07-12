using TheraFlow.Shared.Audit;
using TheraFlow.Shared.Domain;
using TheraFlow.Shared.Exceptions;

namespace TheraFlow.Scheduling.Domain;

/// <summary>
/// A booked session. Status transitions are encapsulated here so "only a Scheduled appointment
/// can be completed or cancelled" is a property of the entity, not something every caller has to
/// remember to re-check.
/// </summary>
public class Appointment : BaseEntity, IPatientRelatedEntity
{
    public Guid TherapistId { get; private set; }

    public Guid PatientId { get; private set; }

    Guid? IPatientRelatedEntity.PatientId => PatientId;

    public DateTimeOffset StartUtc { get; private set; }

    public DateTimeOffset EndUtc { get; private set; }

    public AppointmentStatus Status { get; private set; }

    public string? CancellationReason { get; private set; }

    private Appointment()
    {
    }

    public static Appointment Schedule(Guid therapistId, Guid patientId, DateTimeOffset startUtc, DateTimeOffset endUtc)
    {
        if (endUtc <= startUtc)
        {
            throw new ValidationFailedException("Appointment end time must be after start time.");
        }

        return new Appointment
        {
            TherapistId = therapistId,
            PatientId = patientId,
            StartUtc = startUtc,
            EndUtc = endUtc,
            Status = AppointmentStatus.Scheduled,
        };
    }

    /// <summary>True if this appointment's time range overlaps the given range. Two ranges that
    /// merely touch at an endpoint (one starts exactly when the other ends) do not overlap.</summary>
    public bool OverlapsWith(DateTimeOffset otherStartUtc, DateTimeOffset otherEndUtc) =>
        StartUtc < otherEndUtc && otherStartUtc < EndUtc;

    /// <summary>Moves a still-Scheduled appointment to a new time. Callers must re-run conflict
    /// and availability checks against the new range before calling this — it only enforces the
    /// entity's own invariants (Scheduled status, end after start).</summary>
    public void Reschedule(DateTimeOffset newStartUtc, DateTimeOffset newEndUtc)
    {
        EnsureScheduled();

        if (newEndUtc <= newStartUtc)
        {
            throw new ValidationFailedException("Appointment end time must be after start time.");
        }

        StartUtc = newStartUtc;
        EndUtc = newEndUtc;
    }

    public void Complete()
    {
        EnsureScheduled();
        Status = AppointmentStatus.Completed;
    }

    public void Cancel(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationFailedException("Cancellation reason is required.");
        }

        EnsureScheduled();
        Status = AppointmentStatus.Cancelled;
        CancellationReason = reason;
    }

    public void MarkNoShow()
    {
        EnsureScheduled();
        Status = AppointmentStatus.NoShow;
    }

    private void EnsureScheduled()
    {
        if (Status != AppointmentStatus.Scheduled)
        {
            throw new ConflictException(
                $"Only appointments in {AppointmentStatus.Scheduled} status can transition; current status is {Status}.");
        }
    }
}
