using TheraFlow.Scheduling.Domain;

namespace TheraFlow.UnitTests.Scheduling;

public class AppointmentConflictCheckerTests
{
    private static readonly DateTimeOffset Start = new(2026, 8, 3, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = Start.AddHours(1);

    [Fact]
    public void HasConflict_ReturnsTrue_WhenOverlappingScheduledAppointmentExists()
    {
        var therapistId = Guid.NewGuid();
        var existing = Appointment.Schedule(therapistId, Guid.NewGuid(), Start, End);

        var hasConflict = AppointmentConflictChecker.HasConflict(
            [existing], Start.AddMinutes(30), Start.AddMinutes(90));

        Assert.True(hasConflict);
    }

    [Fact]
    public void HasConflict_ReturnsFalse_WhenNoOverlap()
    {
        var existing = Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, End);

        var hasConflict = AppointmentConflictChecker.HasConflict(
            [existing], Start.AddHours(2), Start.AddHours(3));

        Assert.False(hasConflict);
    }

    [Theory]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.NoShow)]
    public void HasConflict_IgnoresAppointmentsNotInScheduledStatus(AppointmentStatus status)
    {
        var existing = Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, End);
        switch (status)
        {
            case AppointmentStatus.Cancelled: existing.Cancel("freed up"); break;
            case AppointmentStatus.Completed: existing.Complete(); break;
            case AppointmentStatus.NoShow: existing.MarkNoShow(); break;
        }

        var hasConflict = AppointmentConflictChecker.HasConflict([existing], Start, End);

        Assert.False(hasConflict);
    }

    [Fact]
    public void HasConflict_ExcludesGivenAppointmentId_ForRescheduleScenario()
    {
        var existing = Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, End);

        // Rescheduling the same appointment to the same slot should not conflict with itself.
        var hasConflict = AppointmentConflictChecker.HasConflict(
            [existing], Start, End, excludeAppointmentId: existing.Id);

        Assert.False(hasConflict);
    }
}
