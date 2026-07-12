using TheraFlow.Scheduling.Domain;
using TheraFlow.Shared.Exceptions;

namespace TheraFlow.UnitTests.Scheduling;

public class AppointmentTests
{
    private static readonly DateTimeOffset Start = new(2026, 8, 3, 10, 0, 0, TimeSpan.Zero); // a Monday
    private static readonly DateTimeOffset End = Start.AddHours(1);

    [Fact]
    public void Schedule_CreatesAppointmentInScheduledStatus()
    {
        var appointment = Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, End);

        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
        Assert.Null(appointment.CancellationReason);
    }

    [Fact]
    public void Schedule_ThrowsValidation_WhenEndIsNotAfterStart()
    {
        Assert.Throws<ValidationFailedException>(() => Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, Start));
    }

    [Fact]
    public void Complete_FromScheduled_TransitionsToCompleted()
    {
        var appointment = Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, End);

        appointment.Complete();

        Assert.Equal(AppointmentStatus.Completed, appointment.Status);
    }

    [Theory]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.NoShow)]
    public void Complete_FromNonScheduledStatus_ThrowsConflict(AppointmentStatus initialStatus)
    {
        var appointment = CreateAppointmentInStatus(initialStatus);

        Assert.Throws<ConflictException>(() => appointment.Complete());
    }

    [Fact]
    public void Cancel_FromScheduled_TransitionsToCancelledAndRecordsReason()
    {
        var appointment = Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, End);

        appointment.Cancel("Patient requested reschedule");

        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);
        Assert.Equal("Patient requested reschedule", appointment.CancellationReason);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Cancel_WithoutReason_ThrowsValidation(string? reason)
    {
        var appointment = Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, End);

        Assert.Throws<ValidationFailedException>(() => appointment.Cancel(reason!));
    }

    [Theory]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.NoShow)]
    public void Cancel_FromNonScheduledStatus_ThrowsConflict(AppointmentStatus initialStatus)
    {
        var appointment = CreateAppointmentInStatus(initialStatus);

        Assert.Throws<ConflictException>(() => appointment.Cancel("too late"));
    }

    [Fact]
    public void Reschedule_FromScheduled_UpdatesStartAndEnd()
    {
        var appointment = Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, End);
        var newStart = Start.AddDays(1);
        var newEnd = newStart.AddHours(1);

        appointment.Reschedule(newStart, newEnd);

        Assert.Equal(newStart, appointment.StartUtc);
        Assert.Equal(newEnd, appointment.EndUtc);
        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
    }

    [Fact]
    public void Reschedule_ThrowsValidation_WhenEndIsNotAfterStart()
    {
        var appointment = Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, End);

        Assert.Throws<ValidationFailedException>(() => appointment.Reschedule(Start, Start));
    }

    [Theory]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.NoShow)]
    public void Reschedule_FromNonScheduledStatus_ThrowsConflict(AppointmentStatus initialStatus)
    {
        var appointment = CreateAppointmentInStatus(initialStatus);

        Assert.Throws<ConflictException>(() => appointment.Reschedule(Start.AddDays(1), End.AddDays(1)));
    }

    [Fact]
    public void MarkNoShow_FromScheduled_TransitionsToNoShow()
    {
        var appointment = Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, End);

        appointment.MarkNoShow();

        Assert.Equal(AppointmentStatus.NoShow, appointment.Status);
    }

    [Theory]
    [InlineData(true, 0, 30)] // overlaps: starts 30 min into the existing appointment
    [InlineData(true, -30, 30)] // overlaps: fully contains the existing appointment
    [InlineData(false, 60, 90)] // adjacent, touching at EndUtc — not an overlap
    [InlineData(false, -60, 0)] // adjacent, touching at StartUtc — not an overlap
    [InlineData(false, 120, 180)] // no overlap at all
    public void OverlapsWith_DetectsOverlapCorrectly(bool expectedOverlap, int offsetStartMinutes, int offsetEndMinutes)
    {
        var appointment = Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, End);

        var otherStart = Start.AddMinutes(offsetStartMinutes);
        var otherEnd = Start.AddMinutes(offsetEndMinutes);

        Assert.Equal(expectedOverlap, appointment.OverlapsWith(otherStart, otherEnd));
    }

    private static Appointment CreateAppointmentInStatus(AppointmentStatus status)
    {
        var appointment = Appointment.Schedule(Guid.NewGuid(), Guid.NewGuid(), Start, End);

        switch (status)
        {
            case AppointmentStatus.Completed:
                appointment.Complete();
                break;
            case AppointmentStatus.Cancelled:
                appointment.Cancel("setup");
                break;
            case AppointmentStatus.NoShow:
                appointment.MarkNoShow();
                break;
            case AppointmentStatus.Scheduled:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(status));
        }

        return appointment;
    }
}
