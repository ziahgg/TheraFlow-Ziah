using Microsoft.AspNetCore.Mvc;
using TheraFlow.Shared.Exceptions;

namespace TheraFlow.Api.Middleware;

/// <summary>
/// Guarantees every error response — expected or not — is a consistent RFC 7807 problem+json
/// body, never a bare status code or an unhandled-exception stack trace leaked to the client.
/// <see cref="DomainException"/> subclasses map to precise status codes (404/409/403/400); any
/// other exception is logged at Error level and returned as a generic 500 with no exception
/// detail exposed (the message would otherwise risk leaking internal implementation details).
/// </summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (DomainException ex)
        {
            var statusCode = ex switch
            {
                NotFoundException => StatusCodes.Status404NotFound,
                ConflictException => StatusCodes.Status409Conflict,
                ForbiddenException => StatusCodes.Status403Forbidden,
                ValidationFailedException => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status400BadRequest,
            };

            logger.LogInformation(ex, "Request failed with {ExceptionType}: {Message}", ex.GetType().Name, ex.Message);

            await WriteProblemAsync(context, statusCode, ex.GetType().Name, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception processing {Method} {Path}", context.Request.Method, context.Request.Path);

            await WriteProblemAsync(
                context, StatusCodes.Status500InternalServerError, "InternalServerError",
                "An unexpected error occurred. It has been logged.");
        }
    }

    private static async Task WriteProblemAsync(HttpContext context, int statusCode, string title, string detail)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path,
        };

        await context.Response.WriteAsJsonAsync(problem);
    }
}
