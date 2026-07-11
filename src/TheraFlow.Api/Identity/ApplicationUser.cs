using Microsoft.AspNetCore.Identity;

namespace TheraFlow.Api.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
}
