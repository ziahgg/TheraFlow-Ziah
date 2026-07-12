using Microsoft.EntityFrameworkCore;
using TheraFlow.Scheduling.Domain;
using TheraFlow.Shared.Audit;
using TheraFlow.Shared.Exceptions;
using TheraFlow.Shared.Security;

namespace TheraFlow.Scheduling.Application;

/// <summary>
/// Patient Create/Update/Delete are captured automatically by the audit interceptor (Patient
/// implements <see cref="IPatientRelatedEntity"/>) — only the explicit Read audit call below is
/// this service's own responsibility. See docs/adr/ADR-002-audit-strategy.md.
/// </summary>
public class PatientDirectoryService(ISchedulingDbContext db, ActingTherapistResolver therapistResolver, IAuditLogger auditLogger)
{
    public async Task<Patient> CreateAsync(
        string fullName, DateOnly dateOfBirth, string email, string? phone, Guid assignedTherapistId,
        CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
        SchedulingAuthorization.EnsureCanManage(currentUser, acting, assignedTherapistId);

        await EnsureTherapistExistsAsync(assignedTherapistId, cancellationToken);

        var patient = new Patient
        {
            FullName = fullName,
            DateOfBirth = dateOfBirth,
            Email = email,
            Phone = phone,
            AssignedTherapistId = assignedTherapistId,
        };

        db.Patients.Add(patient);
        await db.SaveChangesAsync(cancellationToken);
        return patient;
    }

    public async Task<Patient> GetAsync(Guid patientId, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var patient = await GetForOwnershipCheckAsync(patientId, currentUser, cancellationToken);

        await auditLogger.LogAsync(AuditAction.Read, nameof(Patient), patient.Id, patient.Id, currentUser,
            cancellationToken: cancellationToken);
        return patient;
    }

    public async Task<IReadOnlyList<Patient>> ListAsync(CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        if (currentUser.IsInRole(Roles.Admin))
        {
            return await db.Patients.OrderBy(p => p.FullName).ToListAsync(cancellationToken);
        }

        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
        if (acting is null)
        {
            return [];
        }

        return await db.Patients
            .Where(p => p.AssignedTherapistId == acting.Id)
            .OrderBy(p => p.FullName)
            .ToListAsync(cancellationToken);
    }

    public async Task<Patient> UpdateAsync(
        Guid patientId, string fullName, DateOnly dateOfBirth, string email, string? phone, Guid assignedTherapistId,
        CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var patient = await GetForOwnershipCheckAsync(patientId, currentUser, cancellationToken); // no read-audit noise on a write path

        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
        SchedulingAuthorization.EnsureCanManage(currentUser, acting, assignedTherapistId); // ownership of the (possibly new) assignment

        await EnsureTherapistExistsAsync(assignedTherapistId, cancellationToken);

        patient.FullName = fullName;
        patient.DateOfBirth = dateOfBirth;
        patient.Email = email;
        patient.Phone = phone;
        patient.AssignedTherapistId = assignedTherapistId;

        await db.SaveChangesAsync(cancellationToken);
        return patient;
    }

    /// <summary>Admin-only. Behavioral health records are not deleted by therapists in this
    /// system — retention/compliance policy is out of scope for this portfolio project, but
    /// restricting hard deletes to Admin keeps the door open for a soft-delete policy later.</summary>
    public async Task DeleteAsync(Guid patientId, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsInRole(Roles.Admin))
        {
            throw new ForbiddenException("Only Admin may delete patient records.");
        }

        var patient = await db.Patients.FindAsync([patientId], cancellationToken)
            ?? throw new NotFoundException($"Patient '{patientId}' not found.");

        db.Patients.Remove(patient);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Patient> GetForOwnershipCheckAsync(Guid patientId, CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var patient = await db.Patients.FindAsync([patientId], cancellationToken)
            ?? throw new NotFoundException($"Patient '{patientId}' not found.");

        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
        SchedulingAuthorization.EnsureCanManage(currentUser, acting, patient.AssignedTherapistId);
        return patient;
    }

    private async Task EnsureTherapistExistsAsync(Guid therapistId, CancellationToken cancellationToken)
    {
        if (!await db.Therapists.AnyAsync(t => t.Id == therapistId, cancellationToken))
        {
            throw new NotFoundException($"Therapist '{therapistId}' not found.");
        }
    }
}
