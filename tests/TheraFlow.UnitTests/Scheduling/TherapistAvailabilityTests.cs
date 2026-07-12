using TheraFlow.Scheduling.Domain;
using TheraFlow.Shared.Exceptions;

namespace TheraFlow.UnitTests.Scheduling;

public class TherapistAvailabilityTests
{
    [Fact]
    public void Create_ThrowsValidation_WhenEndTimeIsNotAfterStartTime()
    {
        Assert.Throws<ValidationFailedException>(() =>
            TherapistAvailability.Create(Guid.NewGuid(), DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(9, 0)));
    }

    [Fact]
    public void Covers_ReturnsTrue_ForRequestFullyInsideWindow()
    {
        var availability = TherapistAvailability.Create(
            Guid.NewGuid(), DayOfWeek.Wednesday, new TimeOnly(9, 0), new TimeOnly(17, 0));

        Assert.True(availability.Covers(DayOfWeek.Wednesday, new TimeOnly(9, 0), new TimeOnly(17, 0)));
    }

    [Fact]
    public void Covers_ReturnsFalse_ForDifferentDay()
    {
        var availability = TherapistAvailability.Create(
            Guid.NewGuid(), DayOfWeek.Wednesday, new TimeOnly(9, 0), new TimeOnly(17, 0));

        Assert.False(availability.Covers(DayOfWeek.Thursday, new TimeOnly(9, 0), new TimeOnly(10, 0)));
    }
}
