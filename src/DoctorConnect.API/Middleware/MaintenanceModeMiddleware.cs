using System.Text.Json;
using Microsoft.Extensions.Options;

namespace DoctorConnect.API.Middleware;

/// <summary>Configuration for maintenance mode. Bound from <c>MaintenanceMode</c> config section.</summary>
public class MaintenanceModeOptions
{
    /// <summary>When <c>true</c>, all requests (except bypasses) receive 503.</summary>
    public bool IsEnabled { get; set; } = false;

    /// <summary>Human-readable message included in the 503 JSON response.</summary>
    public string Message { get; set; } =
        "DoctorConnect is temporarily unavailable for scheduled maintenance. Please try again shortly.";

    /// <summary>
    /// Optional UTC timestamp of when the maintenance window ends.
    /// Drives the <c>Retry-After</c> response header.
    /// </summary>
    public DateTime? EstimatedEndUtc { get; set; }

    /// <summary>
    /// Client IP addresses (or CIDR prefixes) that bypass the maintenance gate.
    /// Useful for internal health checks, admin access, or CI smoke tests.
    /// </summary>
    public string[] BypassIPs { get; set; } = [];

    /// <summary>
    /// Request path prefixes that always bypass maintenance mode.
    /// Defaults cover the health check and browser favicon.
    /// </summary>
    public string[] BypassPaths { get; set; } = ["/health", "/favicon.ico"];
}

/// <summary>
/// Short-circuits all incoming requests with <c>503 Service Unavailable</c> when maintenance mode is active.
///
/// <para>
/// Supports hot-reload via <see cref="IOptionsMonitor{T}"/> — toggling <c>MaintenanceMode:IsEnabled</c>
/// in appsettings (or an Azure App Configuration override) takes effect immediately without a restart.
/// </para>
///
/// <para>
/// Bypass order: configured paths → /swagger (Development only) → configured IP list.
/// </para>
/// </summary>
public class MaintenanceModeMiddleware
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly RequestDelegate _next;
    private readonly IOptionsMonitor<MaintenanceModeOptions> _optionsMonitor;
    private readonly ILogger<MaintenanceModeMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public MaintenanceModeMiddleware(
        RequestDelegate next,
        IOptionsMonitor<MaintenanceModeOptions> optionsMonitor,
        ILogger<MaintenanceModeMiddleware> logger,
        IHostEnvironment env)
    {
        _next           = next;
        _optionsMonitor = optionsMonitor;
        _logger         = logger;
        _env            = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var options = _optionsMonitor.CurrentValue;

        if (!options.IsEnabled)
        {
            await _next(context);
            return;
        }

        // ── Bypass checks ─────────────────────────────────────────────────────

        if (IsPathBypassed(context.Request.Path, options))
        {
            await _next(context);
            return;
        }

        // Swagger UI is always accessible in Development so the team can test
        if (_env.IsDevelopment() && context.Request.Path.StartsWithSegments("/swagger"))
        {
            await _next(context);
            return;
        }

        if (IsIpBypassed(context, options))
        {
            _logger.LogInformation(
                "Maintenance mode bypassed for trusted IP {ClientIP}",
                GetClientIp(context));
            await _next(context);
            return;
        }

        // ── 503 response ──────────────────────────────────────────────────────

        _logger.LogWarning(
            "Request blocked by maintenance mode: {Method} {Path}",
            context.Request.Method,
            context.Request.Path);

        context.Response.StatusCode  = StatusCodes.Status503ServiceUnavailable;
        context.Response.ContentType = "application/json";

        if (options.EstimatedEndUtc.HasValue)
        {
            var retryAfterSeconds = (int)(options.EstimatedEndUtc.Value - DateTime.UtcNow).TotalSeconds;
            if (retryAfterSeconds > 0)
                context.Response.Headers["Retry-After"] = retryAfterSeconds.ToString();
        }

        var body = new
        {
            success          = false,
            code             = "MAINTENANCE_MODE",
            message          = options.Message,
            estimatedEndUtc  = options.EstimatedEndUtc
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(body, _jsonOptions));
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static bool IsPathBypassed(PathString path, MaintenanceModeOptions options)
        => options.BypassPaths.Any(bp =>
            path.StartsWithSegments(bp, StringComparison.OrdinalIgnoreCase));

    private static bool IsIpBypassed(HttpContext context, MaintenanceModeOptions options)
    {
        if (options.BypassIPs.Length == 0) return false;
        var clientIp = GetClientIp(context);
        return options.BypassIPs.Any(ip =>
            clientIp.StartsWith(ip, StringComparison.OrdinalIgnoreCase));
    }

    private static string GetClientIp(HttpContext context)
    {
        // Respect X-Forwarded-For set by a trusted reverse proxy / Azure Front Door
        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwarded))
            return forwarded.Split(',')[0].Trim();

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
