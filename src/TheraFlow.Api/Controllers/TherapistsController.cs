using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheraFlow.Api.Contracts;
using TheraFlow.Api.Extensions;
using TheraFlow.Api.Identity;
using TheraFlow.Scheduling.Application;

namespace TheraFlow.Api.Controllers;

[ApiController]
[Route("api/scheduling/therapists")]
[Authorize]
public class TherapistsController(TherapistDirectoryService therapists) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = Policies.RequireAdmin)]
    public async Task<ActionResult<TherapistResponse>> Create(CreateTherapistRequest request, CancellationToken cancellationToken)
    {
        var therapist = await therapists.CreateAsync(request.FullName, request.LicenseNumber, request.IdentityUserId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = therapist.Id }, TherapistResponse.From(therapist));
    }

    [HttpGet]
    [Authorize(Policy = Policies.RequireTherapistOrAdmin)]
    public async Task<ActionResult<IReadOnlyList<TherapistResponse>>> List(CancellationToken cancellationToken)
    {
        var result = await therapists.ListAsync(User.ToCurrentUser(), cancellationToken);
        return Ok(result.Select(TherapistResponse.From));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Policies.RequireTherapistOrAdmin)]
    public async Task<ActionResult<TherapistResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var therapist = await therapists.GetAsync(id, User.ToCurrentUser(), cancellationToken);
        return Ok(TherapistResponse.From(therapist));
    }

    [HttpGet("{id:guid}/availability")]
    [Authorize(Policy = Policies.RequireTherapistOrAdmin)]
    public async Task<ActionResult<IReadOnlyList<AvailabilityResponse>>> ListAvailability(Guid id, CancellationToken cancellationToken)
    {
        var result = await therapists.ListAvailabilityAsync(id, User.ToCurrentUser(), cancellationToken);
        return Ok(result.Select(AvailabilityResponse.From));
    }

    [HttpPost("{id:guid}/availability")]
    [Authorize(Policy = Policies.RequireTherapistOrAdmin)]
    public async Task<ActionResult<AvailabilityResponse>> AddAvailability(
        Guid id, CreateAvailabilityRequest request, CancellationToken cancellationToken)
    {
        var availability = await therapists.AddAvailabilityAsync(
            id, request.DayOfWeek, request.StartTime, request.EndTime, User.ToCurrentUser(), cancellationToken);

        return CreatedAtAction(nameof(ListAvailability), new { id }, AvailabilityResponse.From(availability));
    }

    [HttpDelete("{id:guid}/availability/{availabilityId:guid}")]
    [Authorize(Policy = Policies.RequireTherapistOrAdmin)]
    public async Task<IActionResult> RemoveAvailability(Guid id, Guid availabilityId, CancellationToken cancellationToken)
    {
        await therapists.RemoveAvailabilityAsync(id, availabilityId, User.ToCurrentUser(), cancellationToken);
        return NoContent();
    }
}
