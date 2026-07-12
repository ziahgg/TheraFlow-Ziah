using TheraFlow.Shared.Domain;
using TheraFlow.Shared.Exceptions;

namespace TheraFlow.Scheduling.Domain;

/// <summary>
/// A recurring weekly window during which a therapist can be booked. Day/time values are treated
/// as UTC throughout the module — there is no per-therapist timezone concept in this portfolio
/// scope, so callers are expected to express availability in UTC.
/// </summary>
public class TherapistAvailability : BaseEntity
{
    public Guid TherapistId { get; private set; }

    public DayOfWeek DayOfWeek { get; private set; }

    public TimeOnly StartTime { get; private set; }

    public TimeOnly EndTime { get; private set; }

    private TherapistAvailability()
    {
    }

    public static TherapistAvailability Create(Guid therapistId, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime)
    {
        if (endTime <= startTime)
        {
            throw new ValidationFailedException("Availability end time must be after start time.");
        }

        return new TherapistAvailability
        {
            TherapistId = therapistId,
            DayOfWeek = dayOfWeek,
            StartTime = startTime,
            EndTime = endTime,
        };
    }

    public bool Covers(DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime) =>
        DayOfWeek == dayOfWeek && StartTime <= startTime && endTime <= EndTime;
}
