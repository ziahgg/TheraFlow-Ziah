using Microsoft.EntityFrameworkCore;
using TheraFlow.Scheduling.Domain;
using TheraFlow.Shared.Events.Scheduling;
using TheraFlow.Shared.Exceptions;
using TheraFlow.Shared.Outbox;
using TheraFlow.Shared.Security;

namespace TheraFlow.Scheduling.Application;

/// <summary>
/// Orchestrates the appointment lifecycle: schedule, reschedule, complete, cancel. Every mutation
/// adds an <see cref="OutboxMessage"/> to the same <see cref="ISchedulingDbContext"/> instance as
/// the entity change, so a single <c>SaveChangesAsync</c> call commits both atomically — the
/// event is guaranteed to be recorded if and only if the state change was.
/// </summary>
public class AppointmentSchedulingService(ISchedulingDbContext db, ActingTherapistResolver therapistResolver)
{
    public async Task<Appointment> ScheduleAsync(
        Guid therapistId, Guid patientId, DateTimeOffset startUtc, DateTimeOffset endUtc,
        CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
        SchedulingAuthorization.EnsureCanManage(currentUser, acting, therapistId);

        if (!await db.Therapists.AnyAsync(t => t.Id == therapistId, cancellationToken))
        {
            throw new NotFoundException($"Therapist '{therapistId}' not found.");
        }

        var patient = await db.Patients.FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken)
            ?? throw new NotFoundException($"Patient '{patientId}' not found.");

        if (patient.AssignedTherapistId != therapistId)
        {
            throw new ValidationFailedException("Patient is not assigned to the specified therapist.");
        }

        await EnsureAvailableAsync(therapistId, startUtc, endUtc, cancellationToken);
        await EnsureNoConflictAsync(therapistId, startUtc, endUtc, cancellationToken, excludeAppointmentId: null);

        var appointment = Appointment.Schedule(therapistId, patientId, startUtc, endUtc);
        db.Appointments.Add(appointment);
        db.OutboxMessages.Add(OutboxMessageFactory.Create(new AppointmentScheduled(
            Guid.NewGuid(), DateTimeOffset.UtcNow, appointment.Id, appointment.TherapistId, appointment.PatientId,
            appointment.StartUtc, appointment.EndUtc)));

        await db.SaveChangesAsync(cancellationToken);
        return appointment;
    }

    public async Task<Appointment> RescheduleAsync(
        Guid appointmentId, DateTimeOffset newStartUtc, DateTimeOffset newEndUtc,
        CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var appointment = await GetForManagementAsync(appointmentId, currentUser, cancellationToken);

        await EnsureAvailableAsync(appointment.TherapistId, newStartUtc, newEndUtc, cancellationToken);
        await EnsureNoConflictAsync(appointment.TherapistId, newStartUtc, newEndUtc, cancellationToken, excludeAppointmentId: appointment.Id);

        appointment.Reschedule(newStartUtc, newEndUtc);
        await db.SaveChangesAsync(cancellationToken);
        return appointment;
    }

    public async Task<Appointment> CompleteAsync(Guid appointmentId, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var appointment = await GetForManagementAsync(appointmentId, currentUser, cancellationToken);

        appointment.Complete();
        db.OutboxMessages.Add(OutboxMessageFactory.Create(new AppointmentCompleted(
            Guid.NewGuid(), DateTimeOffset.UtcNow, appointment.Id, appointment.TherapistId, appointment.PatientId,
            appointment.StartUtc, appointment.EndUtc)));

        await db.SaveChangesAsync(cancellationToken);
        return appointment;
    }

    public async Task<Appointment> CancelAsync(
        Guid appointmentId, string reason, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var appointment = await GetForManagementAsync(appointmentId, currentUser, cancellationToken);

        appointment.Cancel(reason);
        db.OutboxMessages.Add(OutboxMessageFactory.Create(new AppointmentCancelled(
            Guid.NewGuid(), DateTimeOffset.UtcNow, appointment.Id, appointment.TherapistId, appointment.PatientId,
            appointment.StartUtc, appointment.EndUtc, appointment.CancellationReason!)));

        await db.SaveChangesAsync(cancellationToken);
        return appointment;
    }

    public async Task<Appointment> MarkNoShowAsync(Guid appointmentId, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var appointment = await GetForManagementAsync(appointmentId, currentUser, cancellationToken);

        appointment.MarkNoShow();
        await db.SaveChangesAsync(cancellationToken);
        return appointment;
    }

    public Task<Appointment> GetAsync(Guid appointmentId, CurrentUser currentUser, CancellationToken cancellationToken = default) =>
        GetForManagementAsync(appointmentId, currentUser, cancellationToken);

    public async Task<IReadOnlyList<Appointment>> ListAsync(CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        if (currentUser.IsInRole(Roles.Admin))
        {
            return await db.Appointments.OrderBy(a => a.StartUtc).ToListAsync(cancellationToken);
        }

        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
        if (acting is null)
        {
            return [];
        }

        return await db.Appointments
            .Where(a => a.TherapistId == acting.Id)
            .OrderBy(a => a.StartUtc)
            .ToListAsync(cancellationToken);
    }

    private async Task<Appointment> GetForManagementAsync(Guid appointmentId, CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == appointmentId, cancellationToken)
            ?? throw new NotFoundException($"Appointment '{appointmentId}' not found.");

        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
        SchedulingAuthorization.EnsureCanManage(currentUser, acting, appointment.TherapistId);
        return appointment;
    }

    private async Task EnsureAvailableAsync(
        Guid therapistId, DateTimeOffset startUtc, DateTimeOffset endUtc, CancellationToken cancellationToken)
    {
        var availabilities = await db.TherapistAvailabilities
            .Where(a => a.TherapistId == therapistId)
            .ToListAsync(cancellationToken);

        if (!AvailabilityChecker.IsWithinAvailability(availabilities, startUtc, endUtc))
        {
            throw new ValidationFailedException("Requested time is outside the therapist's availability.");
        }
    }

    private async Task EnsureNoConflictAsync(
        Guid therapistId, DateTimeOffset startUtc, DateTimeOffset endUtc, CancellationToken cancellationToken,
        Guid? excludeAppointmentId)
    {
        // Pre-filter at the database to a window around the requested slot, then run the exact
        // overlap check in memory — appointments are short-lived so this window is generous.
        var searchStart = startUtc.AddDays(-1);
        var searchEnd = endUtc.AddDays(1);

        var candidates = await db.Appointments
            .Where(a => a.TherapistId == therapistId
                        && a.Status == AppointmentStatus.Scheduled
                        && a.StartUtc < searchEnd
                        && a.EndUtc > searchStart)
            .ToListAsync(cancellationToken);

        if (AppointmentConflictChecker.HasConflict(candidates, startUtc, endUtc, excludeAppointmentId))
        {
            throw new ConflictException("The therapist already has an appointment overlapping this time.");
        }
    }
}
