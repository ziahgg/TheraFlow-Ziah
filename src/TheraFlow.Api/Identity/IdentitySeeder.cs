using Microsoft.AspNetCore.Identity;
using TheraFlow.Shared.Security;

namespace TheraFlow.Api.Identity;

/// <summary>
/// Creates the three application roles and one development user per role. Development-only —
/// intended to run against the local Docker Postgres, not a production database.
/// </summary>
public static class IdentitySeeder
{
    private const string DevPassword = "P@ssword123!";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        await SeedUserAsync(userManager, "therapist@theraflow.dev", "Dev Therapist", Roles.Therapist);
        await SeedUserAsync(userManager, "admin@theraflow.dev", "Dev Admin", Roles.Admin);
        await SeedUserAsync(userManager, "billing@theraflow.dev", "Dev Billing Staff", Roles.BillingStaff);
    }

    private static async Task SeedUserAsync(
        UserManager<ApplicationUser> userManager, string email, string displayName, string role)
    {
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            EmailConfirmed = true,
        };

        var result = await userManager.CreateAsync(user, DevPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to seed user '{email}': {errors}");
        }

        await userManager.AddToRoleAsync(user, role);
    }
}
