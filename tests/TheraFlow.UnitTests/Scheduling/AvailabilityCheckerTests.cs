using TheraFlow.Scheduling.Domain;

namespace TheraFlow.UnitTests.Scheduling;

public class AvailabilityCheckerTests
{
    // 2026-08-03 is a Monday.
    private static readonly DateTimeOffset MondayTenAm = new(2026, 8, 3, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void IsWithinAvailability_ReturnsTrue_WhenRequestFallsInsideWindow()
    {
        var availability = TherapistAvailability.Create(
            Guid.NewGuid(), DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 0));

        var result = AvailabilityChecker.IsWithinAvailability(
            [availability], MondayTenAm, MondayTenAm.AddHours(1));

        Assert.True(result);
    }

    [Fact]
    public void IsWithinAvailability_ReturnsFalse_WhenRequestExtendsPastWindowEnd()
    {
        var availability = TherapistAvailability.Create(
            Guid.NewGuid(), DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 30));

        var result = AvailabilityChecker.IsWithinAvailability(
            [availability], MondayTenAm, MondayTenAm.AddHours(1));

        Assert.False(result);
    }

    [Fact]
    public void IsWithinAvailability_ReturnsFalse_WhenWrongDayOfWeek()
    {
        var availability = TherapistAvailability.Create(
            Guid.NewGuid(), DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(17, 0));

        var result = AvailabilityChecker.IsWithinAvailability(
            [availability], MondayTenAm, MondayTenAm.AddHours(1));

        Assert.False(result);
    }

    [Fact]
    public void IsWithinAvailability_ReturnsFalse_WhenNoAvailabilityRecordsExist()
    {
        var result = AvailabilityChecker.IsWithinAvailability(
            [], MondayTenAm, MondayTenAm.AddHours(1));

        Assert.False(result);
    }

    [Fact]
    public void IsWithinAvailability_ReturnsFalse_WhenAppointmentSpansMidnight()
    {
        var availability = TherapistAvailability.Create(
            Guid.NewGuid(), DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(23, 59));

        var lateNight = new DateTimeOffset(2026, 8, 3, 23, 30, 0, TimeSpan.Zero);
        var result = AvailabilityChecker.IsWithinAvailability(
            [availability], lateNight, lateNight.AddHours(1));

        Assert.False(result);
    }

    [Fact]
    public void IsWithinAvailability_ReturnsTrue_WhenOneOfMultipleWindowsCovers()
    {
        var morning = TherapistAvailability.Create(
            Guid.NewGuid(), DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0));
        var afternoon = TherapistAvailability.Create(
            Guid.NewGuid(), DayOfWeek.Monday, new TimeOnly(13, 0), new TimeOnly(17, 0));

        var result = AvailabilityChecker.IsWithinAvailability(
            [morning, afternoon], MondayTenAm, MondayTenAm.AddHours(1));

        Assert.True(result);
    }
}
