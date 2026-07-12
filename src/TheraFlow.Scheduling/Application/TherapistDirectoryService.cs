using Microsoft.EntityFrameworkCore;
using TheraFlow.Scheduling.Domain;
using TheraFlow.Shared.Events.Scheduling;
using TheraFlow.Shared.Exceptions;
using TheraFlow.Shared.Outbox;
using TheraFlow.Shared.Security;

namespace TheraFlow.Scheduling.Application;

/// <summary>
/// Creating a Therapist profile links an existing Identity user into the scheduling system —
/// that's an administrative action, gated by the RequireAdmin policy at the API layer rather than
/// by an ownership check here (there's no existing Therapist to own the new one).
/// </summary>
public class TherapistDirectoryService(ISchedulingDbContext db, ActingTherapistResolver therapistResolver)
{
    public async Task<Therapist> CreateAsync(
        string fullName, string licenseNumber, Guid identityUserId, CancellationToken cancellationToken = default)
    {
        if (await db.Therapists.AnyAsync(t => t.IdentityUserId == identityUserId, cancellationToken))
        {
            throw new ConflictException("A therapist profile already exists for this identity user.");
        }

        var therapist = new Therapist
        {
            FullName = fullName,
            LicenseNumber = licenseNumber,
            IdentityUserId = identityUserId,
        };

        db.Therapists.Add(therapist);
        db.OutboxMessages.Add(OutboxMessageFactory.Create(new TherapistProfileCreated(
            Guid.NewGuid(), DateTimeOffset.UtcNow, therapist.Id, therapist.IdentityUserId)));
        await db.SaveChangesAsync(cancellationToken);
        return therapist;
    }

    public async Task<Therapist> GetAsync(Guid therapistId, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        var therapist = await db.Therapists.FindAsync([therapistId], cancellationToken)
            ?? throw new NotFoundException($"Therapist '{therapistId}' not found.");

        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
        SchedulingAuthorization.EnsureCanManage(currentUser, acting, therapist.Id);
        return therapist;
    }

    public async Task<IReadOnlyList<Therapist>> ListAsync(CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        if (currentUser.IsInRole(Roles.Admin))
        {
            return await db.Therapists.OrderBy(t => t.FullName).ToListAsync(cancellationToken);
        }

        var acting = await therapistResolver.FindAsync(currentUser, cancellationToken);
        return acting is null ? [] : [acting];
    }

    public async Task<TherapistAvailability> AddAvailabilityAsync(
        Guid therapistId, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime,
        CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        await GetAsync(therapistId, currentUser, cancellationToken); // existence + ownership

        var availability = TherapistAvailability.Create(therapistId, dayOfWeek, startTime, endTime);
        db.TherapistAvailabilities.Add(availability);
        await db.SaveChangesAsync(cancellationToken);
        return availability;
    }

    public async Task<IReadOnlyList<TherapistAvailability>> ListAvailabilityAsync(
        Guid therapistId, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        await GetAsync(therapistId, currentUser, cancellationToken);

        return await db.TherapistAvailabilities
            .Where(a => a.TherapistId == therapistId)
            .OrderBy(a => a.DayOfWeek).ThenBy(a => a.StartTime)
            .ToListAsync(cancellationToken);
    }

    public async Task RemoveAvailabilityAsync(
        Guid therapistId, Guid availabilityId, CurrentUser currentUser, CancellationToken cancellationToken = default)
    {
        await GetAsync(therapistId, currentUser, cancellationToken);

        var availability = await db.TherapistAvailabilities
            .FirstOrDefaultAsync(a => a.Id == availabilityId && a.TherapistId == therapistId, cancellationToken)
            ?? throw new NotFoundException($"Availability '{availabilityId}' not found.");

        db.TherapistAvailabilities.Remove(availability);
        await db.SaveChangesAsync(cancellationToken);
    }
}
