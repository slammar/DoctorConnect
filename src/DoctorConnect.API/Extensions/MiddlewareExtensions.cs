using DoctorConnect.API.Middleware;

namespace DoctorConnect.API.Extensions;

/// <summary>
/// <see cref="IApplicationBuilder"/> extension methods for DoctorConnect custom middleware.
/// Each method documents where it belongs in the pipeline.
/// </summary>
public static class MiddlewareExtensions
{
    /// <summary>
    /// Adds correlation ID propagation.
    /// <para>
    /// <b>Pipeline position:</b> Register as early as possible — before
    /// <see cref="UseRequestLogging"/> and <see cref="UseExceptionHandling"/>
    /// so that all downstream log entries carry the correlation ID.
    /// </para>
    /// </summary>
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app)
        => app.UseMiddleware<CorrelationIdMiddleware>();

    /// <summary>
    /// Adds HTTP security headers (CSP, HSTS, X-Frame-Options, etc.).
    /// <para>
    /// <b>Pipeline position:</b> After compression, before any business middleware.
    /// Headers are appended to <i>all</i> responses including errors.
    /// </para>
    /// </summary>
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
        => app.UseMiddleware<SecurityHeadersMiddleware>();

    /// <summary>
    /// Adds the maintenance mode gate (returns 503 when enabled via configuration).
    /// <para>
    /// <b>Pipeline position:</b> Early in the pipeline so that maintenance mode blocks
    /// all requests before authentication, rate limiting, etc.
    /// Supports hot-reload — no restart required to toggle.
    /// </para>
    /// </summary>
    public static IApplicationBuilder UseMaintenanceMode(this IApplicationBuilder app)
        => app.UseMiddleware<MaintenanceModeMiddleware>();

    /// <summary>
    /// Adds global unhandled-exception handling.
    /// <para>
    /// <b>Pipeline position:</b> After <see cref="UseCorrelationId"/> (so the correlation ID
    /// is available in error responses) but before all business middleware.
    /// </para>
    /// </summary>
    public static IApplicationBuilder UseExceptionHandling(this IApplicationBuilder app)
        => app.UseMiddleware<ExceptionMiddleware>();

    /// <summary>
    /// Adds structured HTTP access logging.
    /// <para>
    /// <b>Pipeline position:</b> After <see cref="UseCorrelationId"/> and
    /// <see cref="UseExceptionHandling"/> so that all requests — including those that
    /// produce errors — are logged with their final status code.
    /// </para>
    /// </summary>
    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app)
        => app.UseMiddleware<RequestLoggingMiddleware>();
}
