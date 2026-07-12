using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TheraFlow.Audit.Application;
using TheraFlow.Audit.Domain;
using TheraFlow.Shared.Audit;
using TheraFlow.Shared.Security;

namespace TheraFlow.UnitTests.Audit;

public class AuditLoggerTests
{
    [Fact]
    public async Task LogAsync_WhenPersistenceFails_DoesNotThrow()
    {
        var logger = new AuditLogger(new ThrowingAuditDbContext(), NullLogger<AuditLogger>.Instance);
        var currentUser = new CurrentUser(Guid.NewGuid(), [Roles.Therapist]);

        // The whole point of IAuditLogger's contract: a failure to write an audit entry must
        // never propagate and break the operation being audited.
        var exception = await Record.ExceptionAsync(() =>
            logger.LogAsync(AuditAction.Read, "Patient", Guid.NewGuid(), Guid.NewGuid(), currentUser));

        Assert.Null(exception);
    }

    /// <summary>Throws from every member LogAsync touches, simulating a database that is
    /// completely unavailable — without needing a mocking library or a real DbContext.</summary>
    private class ThrowingAuditDbContext : IAuditDbContext
    {
        public DbSet<AuditEntry> AuditEntries => throw new InvalidOperationException("Simulated database failure.");

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Simulated database failure.");
    }
}
