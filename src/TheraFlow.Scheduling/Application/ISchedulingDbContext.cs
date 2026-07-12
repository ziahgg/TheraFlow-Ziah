using Microsoft.EntityFrameworkCore;
using TheraFlow.Scheduling.Domain;
using TheraFlow.Shared.Outbox;

namespace TheraFlow.Scheduling.Application;

/// <summary>
/// The narrow slice of the physical database this module needs. Implemented by
/// <c>TheraFlow.Api.Data.AppDbContext</c> — the module depends on this abstraction, never on EF
/// Core's concrete <c>DbContext</c> type or the Api host that owns it.
/// </summary>
public interface ISchedulingDbContext
{
    DbSet<Therapist> Therapists { get; }

    DbSet<Patient> Patients { get; }

    DbSet<TherapistAvailability> TherapistAvailabilities { get; }

    DbSet<Appointment> Appointments { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
