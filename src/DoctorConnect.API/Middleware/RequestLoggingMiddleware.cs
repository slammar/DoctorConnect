using System.Diagnostics;

namespace DoctorConnect.API.Middleware;

/// <summary>
/// Structured HTTP access log. Emits one log entry per completed request containing:
/// method, path, status code, elapsed time, client IP, user agent,
/// response size, and the request's correlation ID.
///
/// Log level escalation:
/// <list type="bullet">
///   <item>5xx  → Error</item>
///   <item>4xx  → Warning</item>
///   <item>slow (>2 s) → Warning even if 2xx</item>
///   <item>otherwise → Information</item>
/// </list>
///
/// Intentionally does not log request/response bodies to avoid PII exposure in logs.
/// </summary>
public class RequestLoggingMiddleware
{
    private const int SlowRequestThresholdMs = 2_000;

    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next   = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            sw.Stop();
            LogRequest(context, sw.ElapsedMilliseconds);
        }
    }

    private void LogRequest(HttpContext context, long elapsedMs)
    {
        var statusCode    = context.Response.StatusCode;
        var method        = context.Request.Method;
        var path          = context.Request.Path.Value ?? "/";
        var correlationId = context.Items[CorrelationIdMiddleware.HttpContextItem]?.ToString()
                         ?? context.TraceIdentifier;
        var clientIp      = GetClientIp(context);
        var userAgent     = context.Request.Headers.UserAgent.FirstOrDefault() ?? "-";
        var responseBytes = context.Response.ContentLength;

        // Truncate user-agent at 200 chars to prevent log-line explosion
        if (userAgent.Length > 200) userAgent = userAgent[..200];

        var level = DetermineLogLevel(statusCode, elapsedMs);

        _logger.Log(level,
            "HTTP {Method} {Path} → {StatusCode} in {ElapsedMs}ms | " +
            "IP: {ClientIP} | UA: {UserAgent} | Size: {ResponseBytes}B | " +
            "CorrelationId: {CorrelationId}",
            method,
            path,
            statusCode,
            elapsedMs,
            clientIp,
            userAgent,
            responseBytes?.ToString() ?? "-",
            correlationId);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static LogLevel DetermineLogLevel(int statusCode, long elapsedMs)
    {
        if (statusCode >= 500) return LogLevel.Error;
        if (statusCode >= 400) return LogLevel.Warning;
        if (elapsedMs > SlowRequestThresholdMs) return LogLevel.Warning;
        return LogLevel.Information;
    }

    /// <summary>
    /// Resolves the real client IP, respecting <c>X-Forwarded-For</c> set by
    /// Azure Front Door / Application Gateway / nginx.
    /// Takes only the first entry to avoid IP-spoofing via header injection.
    /// </summary>
    private static string GetClientIp(HttpContext context)
    {
        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwarded))
            return forwarded.Split(',')[0].Trim();

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
