using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheraFlow.Api.Contracts;
using TheraFlow.Api.Identity;
using TheraFlow.Audit.Application;
using TheraFlow.Shared.Audit;

namespace TheraFlow.Api.Controllers;

[ApiController]
[Route("api/audit")]
[Authorize(Policy = Policies.RequireAdmin)]
public class AuditController(AuditQueryService auditQuery) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AuditEntryResponse>>> Query(
        [FromQuery] Guid? patientId,
        [FromQuery] Guid? userId,
        [FromQuery] DateTimeOffset? fromUtc,
        [FromQuery] DateTimeOffset? toUtc,
        [FromQuery] AuditAction? action,
        CancellationToken cancellationToken)
    {
        var filter = new AuditQueryFilter(patientId, userId, fromUtc, toUtc, action);
        var entries = await auditQuery.QueryAsync(filter, cancellationToken);
        return Ok(entries.Select(AuditEntryResponse.From));
    }
}
