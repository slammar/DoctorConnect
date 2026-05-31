using System.Text.Json;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace DoctorConnect.Infrastructure.Audit;

public sealed class AuditService : IAuditService
{
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<AuditService> _logger;

    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNamingPolicy    = JsonNamingPolicy.CamelCase,
        WriteIndented           = false,
        DefaultIgnoreCondition  = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    public AuditService(
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AuditService> logger)
    {
        _context             = context;
        _httpContextAccessor = httpContextAccessor;
        _logger              = logger;
    }

    public async Task LogAsync(
        string    action,
        string    entityType,
        string?   entityId      = null,
        object?   oldValue      = null,
        object?   newValue      = null,
        bool      isSuccess     = true,
        string?   errorMessage  = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var http     = _httpContextAccessor.HttpContext;
            var userId   = GetUserId(http);
            var email    = GetUserEmail(http);
            var role     = GetUserRole(http);
            var ip       = GetIpAddress(http);
            var ua       = http?.Request.Headers["User-Agent"].ToString();
            var corrId   = http?.Items["CorrelationId"]?.ToString()
                           ?? http?.TraceIdentifier;

            var entry = new AuditLog
            {
                Timestamp     = DateTime.UtcNow,
                UserId        = userId,
                UserEmail     = email,
                UserRole      = role,
                Action        = action,
                EntityType    = entityType,
                EntityId      = entityId,
                OldValue      = Serialize(oldValue),
                NewValue      = Serialize(newValue),
                IpAddress     = ip,
                UserAgent     = ua?.Length > 500 ? ua[..500] : ua,
                CorrelationId = corrId?.Length > 50 ? corrId[..50] : corrId,
                IsSuccess     = isSuccess,
                ErrorMessage  = errorMessage?.Length > 2000 ? errorMessage[..2000] : errorMessage,
            };

            await _context.AuditLogs.AddAsync(entry, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            // Audit failures must never propagate and break the main operation
            _logger.LogWarning(ex, "Audit log write failed for action={Action} entity={EntityType}", action, entityType);
        }
    }

    private static Guid? GetUserId(HttpContext? http)
    {
        var claim = http?.User.FindFirst("sub")?.Value
                    ?? http?.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var id) ? id : null;
    }

    private static string? GetUserEmail(HttpContext? http)
        => http?.User.FindFirst("email")?.Value
           ?? http?.User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;

    private static string? GetUserRole(HttpContext? http)
        => http?.User.FindFirst("role")?.Value
           ?? http?.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

    private static string? GetIpAddress(HttpContext? http)
    {
        if (http is null) return null;
        var forwarded = http.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwarded))
            return forwarded.Split(',')[0].Trim();
        return http.Connection.RemoteIpAddress?.ToString();
    }

    private static string? Serialize(object? value)
    {
        if (value is null) return null;
        if (value is string s) return s.Length > 4000 ? s[..4000] : s;
        try { return JsonSerializer.Serialize(value, _json); }
        catch { return value.ToString(); }
    }
}
