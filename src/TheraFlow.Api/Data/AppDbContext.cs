using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TheraFlow.Api.Identity;
using TheraFlow.Audit.Application;
using TheraFlow.Audit.Domain;
using TheraFlow.Audit.Persistence;
using TheraFlow.Billing.Application;
using TheraFlow.Billing.Domain;
using TheraFlow.Billing.Persistence;
using TheraFlow.ClinicalNotes.Application;
using TheraFlow.ClinicalNotes.Domain;
using TheraFlow.ClinicalNotes.Persistence;
using TheraFlow.ClinicalNotes.Projections;
using TheraFlow.Scheduling.Application;
using TheraFlow.Scheduling.Domain;
using TheraFlow.Scheduling.Persistence;
using TheraFlow.Shared.Domain;
using TheraFlow.Shared.Outbox;

namespace TheraFlow.Api.Data;

/// <summary>
/// Composition root for the physical database. Each module owns its own schema area and
/// contributes its entity configurations via <c>IEntityTypeConfiguration&lt;T&gt;</c> classes
/// discovered from that module's assembly — modules never reference each other's DbContext.
/// Also hosts ASP.NET Core Identity's user/role tables under the "identity" schema.
///
/// Implements each module's narrow <c>I*DbContext</c> interface so module application services
/// depend on that abstraction rather than this concrete, Api-owned type.
/// </summary>
public class AppDbContext :
    IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>,
    ISchedulingDbContext, IClinicalNotesDbContext, IBillingDbContext, IAuditDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public DbSet<Therapist> Therapists => Set<Therapist>();

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<TherapistAvailability> TherapistAvailabilities => Set<TherapistAvailability>();

    public DbSet<Appointment> Appointments => Set<Appointment>();

    public DbSet<ClinicalNote> ClinicalNotes => Set<ClinicalNote>();

    public DbSet<NoteAmendment> NoteAmendments => Set<NoteAmendment>();

    public DbSet<TherapistDirectoryEntry> TherapistDirectoryEntries => Set<TherapistDirectoryEntry>();

    public DbSet<AppointmentDirectoryEntry> AppointmentDirectoryEntries => Set<AppointmentDirectoryEntry>();

    public DbSet<Invoice> Invoices => Set<Invoice>();

    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Identity tables (AspNetUsers, AspNetRoles, ...) live in their own schema; everything
        // else opts out of it explicitly via ToTable(name, schema).
        modelBuilder.HasDefaultSchema("identity");

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("outbox_messages", "shared");
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Type).IsRequired();
            entity.Property(m => m.Payload).IsRequired();
        });

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TherapistConfiguration).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClinicalNoteConfiguration).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InvoiceConfiguration).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuditEntryConfiguration).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
            }

            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
