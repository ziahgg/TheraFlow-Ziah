using TheraFlow.ClinicalNotes.Domain;
using TheraFlow.ClinicalNotes.Projections;
using TheraFlow.Shared.Exceptions;
using TheraFlow.Shared.Security;

namespace TheraFlow.UnitTests.ClinicalNotes;

public class ClinicalNoteAuthorizationTests
{
    // --- EnsureCanReadContent ---

    [Fact]
    public void EnsureCanReadContent_BillingStaff_AlwaysThrowsForbidden_RegardlessOfOwnership()
    {
        var noteTherapistId = Guid.NewGuid();
        var billingUser = new CurrentUser(Guid.NewGuid(), [Roles.BillingStaff]);

        Assert.Throws<ForbiddenException>(() =>
            ClinicalNoteAuthorization.EnsureCanReadContent(billingUser, actingTherapist: null, noteTherapistId));
    }

    /// <summary>
    /// The explicit proof requested by the task: even a user who holds BOTH Therapist and
    /// BillingStaff roles, and who genuinely owns the note, is still denied content — the
    /// BillingStaff check is unconditional, not just "denied when BillingStaff is their only role."
    /// </summary>
    [Fact]
    public void EnsureCanReadContent_BillingStaff_ThrowsForbidden_EvenWhenAlsoTherapistAndOwnsTheNote()
    {
        var identityUserId = Guid.NewGuid();
        var noteTherapistId = Guid.NewGuid();
        var actingTherapist = new TherapistDirectoryEntry { TherapistId = noteTherapistId, IdentityUserId = identityUserId };
        var dualRoleUser = new CurrentUser(identityUserId, [Roles.Therapist, Roles.BillingStaff]);

        Assert.Throws<ForbiddenException>(() =>
            ClinicalNoteAuthorization.EnsureCanReadContent(dualRoleUser, actingTherapist, noteTherapistId));
    }

    [Fact]
    public void EnsureCanReadContent_Admin_IsAllowed_EvenWithNoTherapistProfile()
    {
        var admin = new CurrentUser(Guid.NewGuid(), [Roles.Admin]);

        ClinicalNoteAuthorization.EnsureCanReadContent(admin, actingTherapist: null, Guid.NewGuid());
    }

    [Fact]
    public void EnsureCanReadContent_OwningTherapist_IsAllowed()
    {
        var identityUserId = Guid.NewGuid();
        var noteTherapistId = Guid.NewGuid();
        var actingTherapist = new TherapistDirectoryEntry { TherapistId = noteTherapistId, IdentityUserId = identityUserId };
        var currentUser = new CurrentUser(identityUserId, [Roles.Therapist]);

        ClinicalNoteAuthorization.EnsureCanReadContent(currentUser, actingTherapist, noteTherapistId);
    }

    [Fact]
    public void EnsureCanReadContent_NonOwningTherapist_ThrowsForbidden()
    {
        var identityUserId = Guid.NewGuid();
        var actingTherapist = new TherapistDirectoryEntry { TherapistId = Guid.NewGuid(), IdentityUserId = identityUserId };
        var currentUser = new CurrentUser(identityUserId, [Roles.Therapist]);

        Assert.Throws<ForbiddenException>(() =>
            ClinicalNoteAuthorization.EnsureCanReadContent(currentUser, actingTherapist, Guid.NewGuid()));
    }

    // --- EnsureIsOwningTherapist ---

    [Fact]
    public void EnsureIsOwningTherapist_Admin_ThrowsForbidden_AdminCannotAuthorOrModifyNotes()
    {
        var admin = new CurrentUser(Guid.NewGuid(), [Roles.Admin]);

        Assert.Throws<ForbiddenException>(() =>
            ClinicalNoteAuthorization.EnsureIsOwningTherapist(admin, actingTherapist: null, Guid.NewGuid()));
    }

    [Fact]
    public void EnsureIsOwningTherapist_OwningTherapist_IsAllowed()
    {
        var identityUserId = Guid.NewGuid();
        var noteTherapistId = Guid.NewGuid();
        var actingTherapist = new TherapistDirectoryEntry { TherapistId = noteTherapistId, IdentityUserId = identityUserId };
        var currentUser = new CurrentUser(identityUserId, [Roles.Therapist]);

        ClinicalNoteAuthorization.EnsureIsOwningTherapist(currentUser, actingTherapist, noteTherapistId);
    }

    [Fact]
    public void EnsureIsOwningTherapist_NonOwningTherapist_ThrowsForbidden()
    {
        var identityUserId = Guid.NewGuid();
        var actingTherapist = new TherapistDirectoryEntry { TherapistId = Guid.NewGuid(), IdentityUserId = identityUserId };
        var currentUser = new CurrentUser(identityUserId, [Roles.Therapist]);

        Assert.Throws<ForbiddenException>(() =>
            ClinicalNoteAuthorization.EnsureIsOwningTherapist(currentUser, actingTherapist, Guid.NewGuid()));
    }

    [Fact]
    public void EnsureIsOwningTherapist_TherapistWithNoProfile_ThrowsForbidden()
    {
        var currentUser = new CurrentUser(Guid.NewGuid(), [Roles.Therapist]);

        Assert.Throws<ForbiddenException>(() =>
            ClinicalNoteAuthorization.EnsureIsOwningTherapist(currentUser, actingTherapist: null, Guid.NewGuid()));
    }
}
