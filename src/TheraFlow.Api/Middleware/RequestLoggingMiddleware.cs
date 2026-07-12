using System.Diagnostics;

namespace TheraFlow.Api.Middleware;

/// <summary>
/// Logs one line per request: method, path, status code, duration, and the caller's user id if
/// authenticated. Deliberately never logs the request or response body — the safest way to
/// guarantee clinical note content and patient names never end up in application logs is to not
/// capture bodies at all, rather than trying to redact specific fields after the fact (which is
/// exactly the kind of thing that's easy to get wrong for a new field someone adds later).
///
/// Registered before <see cref="ExceptionHandlingMiddleware"/> in the pipeline so it observes the
/// final status code after exception handling has already run.
/// </summary>
public class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        await next(context);

        stopwatch.Stop();

        var userId = context.User.Identity?.IsAuthenticated == true
            ? context.User.FindFirst("sub")?.Value ?? context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            : null;

        logger.LogInformation(
            "{Method} {Path} responded {StatusCode} in {ElapsedMs}ms (user={UserId})",
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds,
            userId ?? "anonymous");
    }
}
