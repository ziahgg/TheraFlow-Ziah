namespace TheraFlow.Shared.Audit;

/// <summary>
/// Implemented by entities the automatic audit-capture interceptor (see
/// <c>TheraFlow.Api.Audit.AuditCaptureInterceptor</c>) should record Create/Update/Delete against.
/// Lives in Shared so a module can opt an entity in without referencing TheraFlow.Audit or the Api
/// host — same "contract in Shared, implementation elsewhere" shape as domain events.
/// </summary>
public interface IPatientRelatedEntity
{
    /// <summary>The patient this row is about. Null only if genuinely not yet known (there is no
    /// such case among the entities that currently implement this interface).</summary>
    Guid? PatientId { get; }
}
