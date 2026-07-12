using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TheraFlow.Shared.Security;

namespace TheraFlow.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Builds the framework-agnostic <see cref="CurrentUser"/> module application services expect,
    /// from the current request's JWT claims. The subject claim ("sub") is inbound-mapped by
    /// <c>JwtSecurityTokenHandler</c> to <see cref="ClaimTypes.NameIdentifier"/> by default, so
    /// both are checked.
    /// </summary>
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal)
    {
        var userIdClaim = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                           ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
                           ?? throw new InvalidOperationException("Token is missing a subject claim.");

        var roles = principal.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();

        return new CurrentUser(Guid.Parse(userIdClaim), roles);
    }
}
