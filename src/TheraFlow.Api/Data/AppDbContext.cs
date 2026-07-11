using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TheraFlow.Api.Identity;
using TheraFlow.Shared.Outbox;

namespace TheraFlow.Api.Data;

/// <summary>
/// Composition root for the physical database. Each module owns its own schema area and
/// contributes its entity configurations via <c>IEntityTypeConfiguration&lt;T&gt;</c> classes
/// discovered from that module's assembly — modules never reference each other's DbContext.
/// Also hosts ASP.NET Core Identity's user/role tables under the "identity" schema.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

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

        // Module configurations are discovered from each module assembly as they add entities,
        // e.g. modelBuilder.ApplyConfigurationsFromAssembly(typeof(SchedulingModuleMarker).Assembly)
    }
}
