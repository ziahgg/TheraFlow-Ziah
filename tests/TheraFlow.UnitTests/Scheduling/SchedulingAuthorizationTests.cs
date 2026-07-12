using TheraFlow.Scheduling.Domain;
using TheraFlow.Shared.Exceptions;
using TheraFlow.Shared.Security;

namespace TheraFlow.UnitTests.Scheduling;

public class SchedulingAuthorizationTests
{
    [Fact]
    public void EnsureCanManage_Admin_IsAlwaysAllowed_EvenWithNoTherapistProfile()
    {
        var admin = new CurrentUser(Guid.NewGuid(), [Roles.Admin]);

        SchedulingAuthorization.EnsureCanManage(admin, actingTherapist: null, resourceTherapistId: Guid.NewGuid());
        // No exception thrown => passed.
    }

    [Fact]
    public void EnsureCanManage_Therapist_OwnResource_IsAllowed()
    {
        var identityUserId = Guid.NewGuid();
        var therapist = new Therapist { FullName = "Dr. Lee", LicenseNumber = "LIC-1", IdentityUserId = identityUserId };
        var currentUser = new CurrentUser(identityUserId, [Roles.Therapist]);

        SchedulingAuthorization.EnsureCanManage(currentUser, therapist, resourceTherapistId: therapist.Id);
    }

    [Fact]
    public void EnsureCanManage_Therapist_OtherTherapistsResource_ThrowsForbidden()
    {
        var identityUserId = Guid.NewGuid();
        var therapist = new Therapist { FullName = "Dr. Lee", LicenseNumber = "LIC-1", IdentityUserId = identityUserId };
        var currentUser = new CurrentUser(identityUserId, [Roles.Therapist]);
        var someoneElsesTherapistId = Guid.NewGuid();

        Assert.Throws<ForbiddenException>(() =>
            SchedulingAuthorization.EnsureCanManage(currentUser, therapist, someoneElsesTherapistId));
    }

    [Fact]
    public void EnsureCanManage_TherapistRole_WithNoTherapistProfile_ThrowsForbidden()
    {
        var currentUser = new CurrentUser(Guid.NewGuid(), [Roles.Therapist]);

        Assert.Throws<ForbiddenException>(() =>
            SchedulingAuthorization.EnsureCanManage(currentUser, actingTherapist: null, resourceTherapistId: Guid.NewGuid()));
    }

    [Fact]
    public void EnsureCanManage_NonTherapistNonAdminRole_ThrowsForbidden()
    {
        var currentUser = new CurrentUser(Guid.NewGuid(), [Roles.BillingStaff]);

        Assert.Throws<ForbiddenException>(() =>
            SchedulingAuthorization.EnsureCanManage(currentUser, actingTherapist: null, resourceTherapistId: Guid.NewGuid()));
    }
}
