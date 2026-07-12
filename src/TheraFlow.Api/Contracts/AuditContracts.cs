using TheraFlow.Audit.Domain;
using TheraFlow.Shared.Audit;

namespace TheraFlow.Api.Contracts;

public record AuditEntryResponse(
    Guid Id,
    Guid UserId,
    string UserRole,
    string Action,
    string EntityType,
    Guid EntityId,
    Guid? PatientId,
    DateTimeOffset TimestampUtc,
    string? Metadata)
{
    public static AuditEntryResponse From(AuditEntry e) => new(
        e.Id, e.UserId, e.UserRole, e.Action.ToString(), e.EntityType, e.EntityId, e.PatientId, e.TimestampUtc, e.Metadata);
}
