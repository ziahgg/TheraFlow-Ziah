using TheraFlow.Shared.Audit;

namespace TheraFlow.Audit.Application;

public record AuditQueryFilter(
    Guid? PatientId = null,
    Guid? UserId = null,
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null,
    AuditAction? Action = null);
