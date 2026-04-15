using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TicketNotification.API.Middleware;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            KeyNotFoundException => (StatusCodes.Status404NotFound,
                "Resource not found"),
            ArgumentException => (StatusCodes.Status400BadRequest,
                "Invalid argument"),
            InvalidOperationException => (StatusCodes.Status422UnprocessableEntity,
                "Invalid operation"),
            _ => (StatusCodes.Status500InternalServerError,
                "An unexpected error occurred")
        };

        logger.LogError(exception,
            "Unhandled exception mapped to HTTP {StatusCode}: {Message}",
            statusCode, exception.Message);

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = exception.Message
        }, cancellationToken);

        return true; // exception is handled — do not rethrow
    }
}