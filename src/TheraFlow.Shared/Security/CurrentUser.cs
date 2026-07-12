namespace TheraFlow.Shared.Security;

/// <summary>
/// The authenticated caller, carried into module application services so those services can stay
/// free of any dependency on ASP.NET Core's <c>ClaimsPrincipal</c>/<c>HttpContext</c>. The API
/// layer is responsible for building this from the current request's JWT claims.
/// </summary>
public record CurrentUser(Guid UserId, IReadOnlyList<string> Roles)
{
    public bool IsInRole(string role) => Roles.Contains(role);
}
