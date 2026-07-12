using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheraFlow.Api.Contracts;
using TheraFlow.Api.Extensions;
using TheraFlow.Api.Identity;
using TheraFlow.Scheduling.Application;

namespace TheraFlow.Api.Controllers;

[ApiController]
[Route("api/scheduling/patients")]
[Authorize(Policy = Policies.RequireTherapistOrAdmin)]
public class PatientsController(PatientDirectoryService patients) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<PatientResponse>> Create(CreatePatientRequest request, CancellationToken cancellationToken)
    {
        var patient = await patients.CreateAsync(
            request.FullName, request.DateOfBirth, request.Email, request.Phone, request.AssignedTherapistId,
            User.ToCurrentUser(), cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = patient.Id }, PatientResponse.From(patient));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PatientResponse>>> List(CancellationToken cancellationToken)
    {
        var result = await patients.ListAsync(User.ToCurrentUser(), cancellationToken);
        return Ok(result.Select(PatientResponse.From));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PatientResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var patient = await patients.GetAsync(id, User.ToCurrentUser(), cancellationToken);
        return Ok(PatientResponse.From(patient));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<PatientResponse>> Update(Guid id, UpdatePatientRequest request, CancellationToken cancellationToken)
    {
        var patient = await patients.UpdateAsync(
            id, request.FullName, request.DateOfBirth, request.Email, request.Phone, request.AssignedTherapistId,
            User.ToCurrentUser(), cancellationToken);

        return Ok(PatientResponse.From(patient));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.RequireAdmin)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await patients.DeleteAsync(id, User.ToCurrentUser(), cancellationToken);
        return NoContent();
    }
}
