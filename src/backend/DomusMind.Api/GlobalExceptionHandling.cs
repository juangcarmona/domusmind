using System.Diagnostics;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Infrastructure.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api;

/// <summary>
/// Global exception mapping. The ASP.NET middleware diagnostics are suppressed because they log the full exception
/// message and stack, which can carry household text (ADR-0024, ADR-0025). This handler logs the exception type only,
/// and logs nothing for an expected validation failure (the request chain already logged its outcome).
/// </summary>
public static class GlobalExceptionHandling
{
    public static IApplicationBuilder UseDomusMindExceptionHandler(this IApplicationBuilder app)
        => app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            ExceptionHandler = Handle,
            SuppressDiagnosticsCallback = _ => true,
        });

    private static string CorrelationId(HttpContext context)
        => Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;

    private static async Task Handle(HttpContext context)
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var logger = context.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("GlobalExceptionHandler");

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        if (exception is DbUpdateConcurrencyException)
        {
            logger.LogInformation("Concurrent update rejected for a versioned resource");
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await context.Response.WriteAsJsonAsync(new
            {
                code = "concurrency_conflict",
                error = "This list changed in another session. Refresh and retry.",
                traceId = CorrelationId(context),
            });
            return;
        }

        if (exception is RequestValidationException validationException)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(
                RequestValidationResponse.Create(validationException, CorrelationId(context)));
            return;
        }

        if (exception is HandlerResolutionException resolutionException)
        {
            logger.LogError(
                "Dispatcher handler resolution failed for {HandlerType}",
                resolutionException.HandlerType);

            await context.Response.WriteAsJsonAsync(new
            {
                code = "handler_resolution_failed",
                message = "An internal handler registration is missing.",
                traceId = CorrelationId(context),
            });
            return;
        }

        logger.LogError("Unhandled server exception of type {ExceptionType}", exception?.GetType().Name ?? "unknown");
        await context.Response.WriteAsJsonAsync(new
        {
            code = "internal_server_error",
            message = "An unexpected error occurred.",
            traceId = CorrelationId(context),
        });
    }
}
