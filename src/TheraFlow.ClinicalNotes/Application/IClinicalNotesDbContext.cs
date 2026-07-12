using Microsoft.EntityFrameworkCore;
using TheraFlow.ClinicalNotes.Domain;
using TheraFlow.ClinicalNotes.Projections;
using TheraFlow.Shared.Outbox;

namespace TheraFlow.ClinicalNotes.Application;

/// <summary>
/// The narrow slice of the physical database this module needs. Implemented by
/// <c>TheraFlow.Api.Data.AppDbContext</c> — see <c>TheraFlow.Scheduling.Application.ISchedulingDbContext</c>
/// for why modules depend on this abstraction rather than a concrete EF Core DbContext.
/// </summary>
public interface IClinicalNotesDbContext
{
    DbSet<ClinicalNote> ClinicalNotes { get; }

    DbSet<NoteAmendment> NoteAmendments { get; }

    DbSet<TherapistDirectoryEntry> TherapistDirectoryEntries { get; }

    DbSet<AppointmentDirectoryEntry> AppointmentDirectoryEntries { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
