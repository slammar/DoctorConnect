using Microsoft.Extensions.Options;

namespace DoctorConnect.API.Middleware;

/// <summary>Configuration for security response headers. Bound from <c>SecurityHeaders</c> config section.</summary>
public class SecurityHeadersOptions
{
    /// <summary>
    /// Full Content-Security-Policy directive string.
    /// Set to empty string to omit the header entirely (e.g. when a CDN/WAF manages CSP).
    /// </summary>
    public string ContentSecurityPolicy { get; set; } =
        "default-src 'self'; " +
        "script-src 'self' 'unsafe-inline'; " +   // 'unsafe-inline' required by Swagger UI
        "style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data: blob: https:; " +   // blob: required for avatar upload preview (URL.createObjectURL)
        "font-src 'self' data: https://fonts.gstatic.com; " +
        "connect-src 'self' ws://localhost:* wss://localhost:* https://fonts.googleapis.com; " +   // ws/wss for Angular dev-server HMR
        "frame-ancestors 'none';";

    /// <summary>Emit <c>Strict-Transport-Security</c>. Should be <c>false</c> in Development.</summary>
    public bool EnableHsts { get; set; } = true;

    /// <summary><c>max-age</c> value in days (default 365).</summary>
    public int HstsMaxAgeDays { get; set; } = 365;

    /// <summary>Append <c>includeSubDomains</c> to HSTS header.</summary>
    public bool HstsIncludeSubDomains { get; set; } = true;

    /// <summary>Append <c>preload</c> to HSTS header (requires prior HSTS preload list submission).</summary>
    public bool HstsPreload { get; set; } = false;
}

/// <summary>
/// Appends security headers to every response:
/// <list type="bullet">
///   <item><c>X-Content-Type-Options: nosniff</c> — prevent MIME sniffing</item>
///   <item><c>X-Frame-Options: DENY</c> — prevent clickjacking</item>
///   <item><c>X-XSS-Protection: 1; mode=block</c> — legacy XSS filter</item>
///   <item><c>Referrer-Policy: strict-origin-when-cross-origin</c></item>
///   <item><c>Permissions-Policy</c> — disable unused browser APIs</item>
///   <item><c>Content-Security-Policy</c> — configurable, see <see cref="SecurityHeadersOptions"/></item>
///   <item><c>Strict-Transport-Security</c> — HTTPS only, configurable</item>
///   <item>Removes <c>Server</c> and <c>X-Powered-By</c> fingerprinting headers</item>
/// </list>
/// </summary>
public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly SecurityHeadersOptions _options;

    public SecurityHeadersMiddleware(RequestDelegate next, IOptions<SecurityHeadersOptions> options)
    {
        _next    = next;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Register a callback that fires just before the response headers are sent.
        // This avoids the "headers already sent" problem when exception middleware
        // writes an error body before returning.
        context.Response.OnStarting(() =>
        {
            AddSecurityHeaders(context);
            return Task.CompletedTask;
        });

        await _next(context);
    }

    private void AddSecurityHeaders(HttpContext context)
    {
        var headers = context.Response.Headers;

        // Remove server fingerprinting headers first (Kestrel adds "Server: Kestrel")
        headers.Remove("Server");
        headers.Remove("X-Powered-By");

        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"]        = "DENY";
        headers["X-XSS-Protection"]       = "1; mode=block";
        headers["Referrer-Policy"]        = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"]     = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";

        if (!string.IsNullOrWhiteSpace(_options.ContentSecurityPolicy))
            headers["Content-Security-Policy"] = _options.ContentSecurityPolicy;

        // HSTS must only be sent over HTTPS — emitting it over HTTP is a no-op but confusing
        if (_options.EnableHsts && context.Request.IsHttps)
        {
            var maxAgeSeconds = (int)TimeSpan.FromDays(_options.HstsMaxAgeDays).TotalSeconds;
            var hsts = $"max-age={maxAgeSeconds}";
            if (_options.HstsIncludeSubDomains) hsts += "; includeSubDomains";
            if (_options.HstsPreload)           hsts += "; preload";
            headers["Strict-Transport-Security"] = hsts;
        }
    }
}
