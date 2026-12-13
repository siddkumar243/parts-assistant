using Microsoft.AspNetCore.Mvc;

namespace PartsApi.Middleware;

/// <summary>
/// Catches unhandled exceptions, logs them and returns a clean JSON problem response
/// instead of a stack trace. In Development the message is included to help debugging.
/// </summary>
public sealed class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> log, IHostEnvironment env)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client disconnected - nothing to report.
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = 500,
                Title = "Something went wrong.",
                Detail = env.IsDevelopment() ? ex.Message : "Please try again later."
            });
        }
    }
}
