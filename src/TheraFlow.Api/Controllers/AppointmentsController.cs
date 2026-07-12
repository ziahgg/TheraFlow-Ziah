using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheraFlow.Api.Contracts;
using TheraFlow.Api.Extensions;
using TheraFlow.Api.Identity;
using TheraFlow.Scheduling.Application;

namespace TheraFlow.Api.Controllers;

[ApiController]
[Route("api/scheduling/appointments")]
[Authorize(Policy = Policies.RequireTherapistOrAdmin)]
public class AppointmentsController(AppointmentSchedulingService appointments) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<AppointmentResponse>> Schedule(ScheduleAppointmentRequest request, CancellationToken cancellationToken)
    {
        var appointment = await appointments.ScheduleAsync(
            request.TherapistId, request.PatientId, request.StartUtc, request.EndUtc,
            User.ToCurrentUser(), cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, AppointmentResponse.From(appointment));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AppointmentResponse>>> List(CancellationToken cancellationToken)
    {
        var result = await appointments.ListAsync(User.ToCurrentUser(), cancellationToken);
        return Ok(result.Select(AppointmentResponse.From));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AppointmentResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var appointment = await appointments.GetAsync(id, User.ToCurrentUser(), cancellationToken);
        return Ok(AppointmentResponse.From(appointment));
    }

    /// <summary>Moves a Scheduled appointment to a new time, re-running conflict and availability
    /// checks. There is no DELETE endpoint for appointments — clinical scheduling records are
    /// never hard-deleted in this system; Cancel is the audit-preserving equivalent.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AppointmentResponse>> Reschedule(
        Guid id, RescheduleAppointmentRequest request, CancellationToken cancellationToken)
    {
        var appointment = await appointments.RescheduleAsync(id, request.StartUtc, request.EndUtc, User.ToCurrentUser(), cancellationToken);
        return Ok(AppointmentResponse.From(appointment));
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<ActionResult<AppointmentResponse>> Complete(Guid id, CancellationToken cancellationToken)
    {
        var appointment = await appointments.CompleteAsync(id, User.ToCurrentUser(), cancellationToken);
        return Ok(AppointmentResponse.From(appointment));
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<AppointmentResponse>> Cancel(Guid id, CancelAppointmentRequest request, CancellationToken cancellationToken)
    {
        var appointment = await appointments.CancelAsync(id, request.Reason, User.ToCurrentUser(), cancellationToken);
        return Ok(AppointmentResponse.From(appointment));
    }

    [HttpPost("{id:guid}/no-show")]
    public async Task<ActionResult<AppointmentResponse>> MarkNoShow(Guid id, CancellationToken cancellationToken)
    {
        var appointment = await appointments.MarkNoShowAsync(id, User.ToCurrentUser(), cancellationToken);
        return Ok(AppointmentResponse.From(appointment));
    }
}
