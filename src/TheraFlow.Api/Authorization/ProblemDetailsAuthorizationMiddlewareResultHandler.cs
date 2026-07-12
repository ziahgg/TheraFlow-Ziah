using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;

namespace TheraFlow.Api.Authorization;

/// <summary>
/// By default ASP.NET Core's authorization middleware returns a bare 403 with no response body —
/// inconsistent with every other error path in this API, which returns problem+json via
/// <see cref="TheraFlow.Api.Middleware.ExceptionHandlingMiddleware"/>. This wraps the default
/// handler to add the same RFC 7807 shape for the "authenticated but not allowed" case. The
/// "not authenticated at all" (401) case is handled separately via JwtBearerEvents.OnChallenge in
/// Program.cs, since that fires before the authorization middleware even runs.
/// </summary>
public class ProblemDetailsAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public async Task HandleAsync(
        RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden && context.User.Identity?.IsAuthenticated == true)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/problem+json";

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Forbidden",
                Detail = "You do not have permission to perform this action.",
                Instance = context.Request.Path,
            };

            await context.Response.WriteAsJsonAsync(problem);
            return;
        }

        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }
}
