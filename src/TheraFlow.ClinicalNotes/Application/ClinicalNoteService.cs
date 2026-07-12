using Microsoft.EntityFrameworkCore;
using TheraFlow.ClinicalNotes.Domain;
using TheraFlow.Shared.Audit;
using TheraFlow.Shared.Events.ClinicalNotes;
using TheraFlow.Shared.Exceptions;
using TheraFlow.Shared.Outbox;
using TheraFlow.Shared.Security;

namespace TheraFlow.ClinicalNotes.Application;

/// <summary>
/// Orchestrates the clinical note lifecycle. Write operations (create/edit/sign/amend) are
/// Therapist-only and ownership-checked with no Admin bypass — Admin's role here is oversight
/// (read), never authorship. Read operations split into two shapes: full content
/// (Therapist-own/Admin) and metadata-only (Therapist-own/Admin/BillingStaff) — see
/// <see cref="ClinicalNoteAuthorization"/> for the rules and <see cref="ClinicalNoteMetadata"/>
/// for why BillingStaff structurally cannot receive Content.
///
/// Every write and every read is audited explicitly via <see cref="IAuditLogger"/> — unlike
/// Patient/Appointment/Invoice, ClinicalNote's mutations are NOT captured by the automatic EF Core
/// interceptor, because Sign and Amend need their own precise <see cref="AuditAction"/> values a
/// generic "Update" can't express. See docs/adr/ADR-002-audit-strategy.md.
/// </summary>
public class ClinicalNoteService(
    IClinicalNotesDbContext db, ActingTherapistResolver therapistResolver, IAuditLogger auditLogger)
{
    public async Task<ClinicalNote> CreateDraftAsync(
        Guid appointmentId, string content, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsInRole(Roles.Therapist))
        {
            throw new ForbiddenException("Only a Therapist may create a clinical note.");
        }

        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken)
            ?? throw new ForbiddenException("No therapist profile is associated with the current user.");

        var appointmentRef = await db.AppointmentDirectoryEntries.FindAsync([appointmentId], cancellationToken)
            ?? throw new NotFoundException($"Appointment '{appointmentId}' not found.");

        if (appointmentRef.TherapistId != acting.TherapistId)
        {
            throw new ValidationFailedException("The appointment does not belong to the current therapist.");
        }

        var note = ClinicalNote.CreateDraft(appointmentId, acting.TherapistId, appointmentRef.PatientId, content);
        db.ClinicalNotes.Add(note);
        await db.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(AuditAction.Create, nameof(ClinicalNote), note.Id, note.PatientId, currentUser,
            cancellationToken: cancellationToken);
        return note;
    }

    public async Task<ClinicalNote> UpdateDraftAsync(
        Guid noteId, string content, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var note = await GetForManagementAsync(noteId, currentUser, cancellationToken);

        note.UpdateContent(content);
        await db.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(AuditAction.Update, nameof(ClinicalNote), note.Id, note.PatientId, currentUser,
            cancellationToken: cancellationToken);
        return note;
    }

    public async Task<ClinicalNote> SignAsync(Guid noteId, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var note = await GetForManagementAsync(noteId, currentUser, cancellationToken);
        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);

        note.Sign(acting!.TherapistId);
        db.OutboxMessages.Add(OutboxMessageFactory.Create(new NoteSigned(
            Guid.NewGuid(), DateTimeOffset.UtcNow, note.Id, note.AppointmentId, note.TherapistId, note.PatientId,
            note.SignedAtUtc!.Value)));

        await db.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(AuditAction.Sign, nameof(ClinicalNote), note.Id, note.PatientId, currentUser,
            cancellationToken: cancellationToken);
        return note;
    }

    public async Task<NoteAmendment> AmendAsync(
        Guid noteId, string content, string reason, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var note = await GetForManagementAsync(noteId, currentUser, cancellationToken);
        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);

        var amendment = note.AddAmendment(content, acting!.TherapistId, reason);
        db.NoteAmendments.Add(amendment);
        db.OutboxMessages.Add(OutboxMessageFactory.Create(new NoteAmended(
            Guid.NewGuid(), DateTimeOffset.UtcNow, note.Id, amendment.Id, note.TherapistId, note.PatientId)));

        await db.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(AuditAction.Amend, nameof(ClinicalNote), note.Id, note.PatientId, currentUser,
            metadata: $"{{\"amendmentId\":\"{amendment.Id}\"}}", cancellationToken: cancellationToken);
        return amendment;
    }

    /// <summary>Full content. Never call this for a BillingStaff caller — it throws.</summary>
    public async Task<ClinicalNote> GetAsync(Guid noteId, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var note = await db.ClinicalNotes.Include(n => n.Amendments).FirstOrDefaultAsync(n => n.Id == noteId, cancellationToken)
            ?? throw new NotFoundException($"Clinical note '{noteId}' not found.");

        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
        ClinicalNoteAuthorization.EnsureCanReadContent(currentUser, acting, note.TherapistId);

        await auditLogger.LogAsync(AuditAction.Read, nameof(ClinicalNote), note.Id, note.PatientId, currentUser,
            metadata: "{\"scope\":\"content\"}", cancellationToken: cancellationToken);
        return note;
    }

    public async Task<IReadOnlyList<ClinicalNote>> ListAsync(CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        if (currentUser.IsInRole(Roles.BillingStaff))
        {
            throw new ForbiddenException("BillingStaff may never read clinical note content.");
        }

        if (currentUser.IsInRole(Roles.Admin))
        {
            return await db.ClinicalNotes.Include(n => n.Amendments).OrderByDescending(n => n.CreatedAt).ToListAsync(cancellationToken);
        }

        if (!currentUser.IsInRole(Roles.Therapist))
        {
            throw new ForbiddenException("Only Therapist or Admin roles may list clinical notes.");
        }

        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
        if (acting is null)
        {
            return [];
        }

        return await db.ClinicalNotes
            .Include(n => n.Amendments)
            .Where(n => n.TherapistId == acting.TherapistId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Metadata only — safe for BillingStaff. BillingStaff and Admin see across all therapists
    /// (billing verification is inherently clinic-wide); a Therapist caller is still restricted to
    /// their own patients' notes.
    /// </summary>
    public async Task<ClinicalNoteMetadata> GetMetadataByAppointmentAsync(
        Guid appointmentId, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var note = await db.ClinicalNotes.FirstOrDefaultAsync(n => n.AppointmentId == appointmentId, cancellationToken);
        if (note is null)
        {
            return ClinicalNoteMetadata.NotFound;
        }

        if (!currentUser.IsInRole(Roles.BillingStaff) && !currentUser.IsInRole(Roles.Admin))
        {
            var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
            ClinicalNoteAuthorization.EnsureIsOwningTherapist(currentUser, acting, note.TherapistId);
        }

        await auditLogger.LogAsync(AuditAction.Read, nameof(ClinicalNote), note.Id, note.PatientId, currentUser,
            metadata: "{\"scope\":\"metadata\"}", cancellationToken: cancellationToken);
        return new ClinicalNoteMetadata(true, note.Id, note.Status.ToString(), note.SignedAtUtc);
    }

    private async Task<ClinicalNote> GetForManagementAsync(Guid noteId, CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var note = await db.ClinicalNotes.Include(n => n.Amendments).FirstOrDefaultAsync(n => n.Id == noteId, cancellationToken)
            ?? throw new NotFoundException($"Clinical note '{noteId}' not found.");

        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
        ClinicalNoteAuthorization.EnsureIsOwningTherapist(currentUser, acting, note.TherapistId);
        return note;
    }
}
