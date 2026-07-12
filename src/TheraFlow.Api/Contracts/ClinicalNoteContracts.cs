using System.ComponentModel.DataAnnotations;
using TheraFlow.ClinicalNotes.Application;
using TheraFlow.ClinicalNotes.Domain;

namespace TheraFlow.Api.Contracts;

public record CreateClinicalNoteRequest(
    [Required] Guid AppointmentId,
    [Required] string Content);

public record UpdateClinicalNoteRequest([Required] string Content);

public record AddAmendmentRequest(
    [Required] string Content,
    [Required] string Reason);

public record NoteAmendmentResponse(Guid Id, string Content, DateTimeOffset CreatedAtUtc, Guid CreatedByTherapistId, string Reason)
{
    public static NoteAmendmentResponse From(NoteAmendment a) => new(a.Id, a.Content, a.CreatedAt, a.CreatedByTherapistId, a.Reason);
}

/// <summary>Full note view — Therapist(own)/Admin only. Includes Content.</summary>
public record ClinicalNoteResponse(
    Guid Id,
    Guid AppointmentId,
    Guid TherapistId,
    Guid PatientId,
    string Content,
    string Status,
    DateTimeOffset? SignedAtUtc,
    Guid? SignedByTherapistId,
    IReadOnlyList<NoteAmendmentResponse> Amendments)
{
    public static ClinicalNoteResponse From(ClinicalNote n) => new(
        n.Id, n.AppointmentId, n.TherapistId, n.PatientId, n.Content, n.Status.ToString(), n.SignedAtUtc, n.SignedByTherapistId,
        [.. n.Amendments.Select(NoteAmendmentResponse.From)]);
}

/// <summary>
/// Metadata-only view — safe for BillingStaff. There is no Content property on this type, so it
/// is structurally impossible for this endpoint to leak note content over the wire.
/// </summary>
public record ClinicalNoteMetadataResponse(bool Exists, Guid? NoteId, string? Status, DateTimeOffset? SignedAtUtc)
{
    public static ClinicalNoteMetadataResponse From(ClinicalNoteMetadata m) => new(m.Exists, m.NoteId, m.Status, m.SignedAtUtc);
}
