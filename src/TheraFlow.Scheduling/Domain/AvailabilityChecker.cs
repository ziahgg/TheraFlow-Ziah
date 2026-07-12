namespace TheraFlow.Scheduling.Domain;

/// <summary>
/// Checks a proposed appointment window against a therapist's weekly availability. All times are
/// compared in UTC (see <see cref="TherapistAvailability"/>). An appointment that spans midnight
/// UTC — crossing into a different day-of-week window — is never considered within availability;
/// this portfolio scope does not model overnight sessions.
/// </summary>
public static class AvailabilityChecker
{
    public static bool IsWithinAvailability(
        IEnumerable<TherapistAvailability> availabilities,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc)
    {
        if (startUtc.UtcDateTime.Date != endUtc.UtcDateTime.Date)
        {
            return false;
        }

        var dayOfWeek = startUtc.UtcDateTime.DayOfWeek;
        var startTime = TimeOnly.FromDateTime(startUtc.UtcDateTime);
        var endTime = TimeOnly.FromDateTime(endUtc.UtcDateTime);

        return availabilities.Any(a => a.Covers(dayOfWeek, startTime, endTime));
    }
}
