using Serilog.Context;

namespace DoctorConnect.API.Middleware;

/// <summary>
/// Ensures every request carries a correlation ID:
///   1. Reads <c>X-Correlation-ID</c> from the incoming request (propagated by Angular / API Gateway).
///   2. Falls back to generating a new compact ID when none is present.
///   3. Echoes the ID back in the response header so the client can correlate frontend errors with backend logs.
///   4. Pushes the ID into Serilog's LogContext — all log statements for this request include it automatically.
///   5. Stores the ID in <c>HttpContext.Items</c> for downstream middleware (ExceptionMiddleware, RequestLoggingMiddleware).
/// </summary>
public class CorrelationIdMiddleware
{
    public const string HeaderName      = "X-Correlation-ID";
    public const string HttpContextItem = "CorrelationId";

    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context);

        // Make available to all downstream middleware and controllers
        context.Items[HttpContextItem] = correlationId;

        // Echo back once the response has started (avoids header-already-sent errors)
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.TryAdd(HeaderName, correlationId);
            return Task.CompletedTask;
        });

        // Push into Serilog — scope ends when the request completes
        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(context);
        }
    }

    /// <summary>
    /// Returns the incoming correlation ID (validated) or generates a new compact one.
    /// Max 64 chars accepted to prevent log-injection via oversized header values.
    /// </summary>
    private static string ResolveCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(HeaderName, out var incoming)
            && !string.IsNullOrWhiteSpace(incoming))
        {
            var value = incoming.ToString();
            return value.Length <= 64 ? value : value[..64];
        }

        // Compact 16-hex-char ID — short enough to not bloat log lines
        return Guid.NewGuid().ToString("N")[..16];
    }
}
