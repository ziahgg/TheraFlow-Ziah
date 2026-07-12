using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheraFlow.Api.Contracts;
using TheraFlow.Api.Extensions;
using TheraFlow.Api.Identity;
using TheraFlow.ClinicalNotes.Application;

namespace TheraFlow.Api.Controllers;

[ApiController]
[Route("api/clinical-notes")]
[Authorize]
public class ClinicalNotesController(ClinicalNoteService notes) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = Policies.RequireTherapist)]
    public async Task<ActionResult<ClinicalNoteResponse>> Create(CreateClinicalNoteRequest request, CancellationToken cancellationToken)
    {
        var note = await notes.CreateDraftAsync(request.AppointmentId, request.Content, User.ToCurrentUser(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = note.Id }, ClinicalNoteResponse.From(note));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.RequireTherapist)]
    public async Task<ActionResult<ClinicalNoteResponse>> UpdateDraft(
        Guid id, UpdateClinicalNoteRequest request, CancellationToken cancellationToken)
    {
        var note = await notes.UpdateDraftAsync(id, request.Content, User.ToCurrentUser(), cancellationToken);
        return Ok(ClinicalNoteResponse.From(note));
    }

    [HttpPost("{id:guid}/sign")]
    [Authorize(Policy = Policies.RequireTherapist)]
    public async Task<ActionResult<ClinicalNoteResponse>> Sign(Guid id, CancellationToken cancellationToken)
    {
        var note = await notes.SignAsync(id, User.ToCurrentUser(), cancellationToken);
        return Ok(ClinicalNoteResponse.From(note));
    }

    [HttpPost("{id:guid}/amendments")]
    [Authorize(Policy = Policies.RequireTherapist)]
    public async Task<ActionResult<NoteAmendmentResponse>> AddAmendment(
        Guid id, AddAmendmentRequest request, CancellationToken cancellationToken)
    {
        var amendment = await notes.AmendAsync(id, request.Content, request.Reason, User.ToCurrentUser(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, NoteAmendmentResponse.From(amendment));
    }

    /// <summary>Full content — Therapist(own)/Admin only. Never reachable by BillingStaff: the
    /// policy already excludes that role, and the service layer independently enforces the same
    /// rule if this endpoint's policy were ever loosened by mistake.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Policies.RequireTherapistOrAdmin)]
    public async Task<ActionResult<ClinicalNoteResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var note = await notes.GetAsync(id, User.ToCurrentUser(), cancellationToken);
        return Ok(ClinicalNoteResponse.From(note));
    }

    [HttpGet]
    [Authorize(Policy = Policies.RequireTherapistOrAdmin)]
    public async Task<ActionResult<IReadOnlyList<ClinicalNoteResponse>>> List(CancellationToken cancellationToken)
    {
        var result = await notes.ListAsync(User.ToCurrentUser(), cancellationToken);
        return Ok(result.Select(ClinicalNoteResponse.From));
    }

    /// <summary>Metadata only — reachable by Therapist(own)/Admin/BillingStaff. The response type
    /// has no Content property, so BillingStaff can verify a note exists for billing purposes
    /// without any path to the clinical text.</summary>
    [HttpGet("by-appointment/{appointmentId:guid}")]
    public async Task<ActionResult<ClinicalNoteMetadataResponse>> GetMetadataByAppointment(
        Guid appointmentId, CancellationToken cancellationToken)
    {
        var metadata = await notes.GetMetadataByAppointmentAsync(appointmentId, User.ToCurrentUser(), cancellationToken);
        return Ok(ClinicalNoteMetadataResponse.From(metadata));
    }
}
