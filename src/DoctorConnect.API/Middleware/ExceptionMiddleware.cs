using System.Net;
using System.Security.Claims;
using System.Text.Json;
using DoctorConnect.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.API.Middleware;

/// <summary>
/// Global exception handler. Catches all unhandled exceptions and converts them to
/// structured JSON error responses, preserving the correlation ID and including
/// the authenticated user ID in error logs for easier incident investigation.
/// </summary>
public class ExceptionMiddleware
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionMiddleware(
        RequestDelegate next,
        ILogger<ExceptionMiddleware> logger,
        IHostEnvironment env)
    {
        _next   = next;
        _logger = logger;
        _env    = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, errorResponse) = exception switch
        {
            NotFoundException ex => (
                HttpStatusCode.NotFound,
                BuildError(context, ex.Code, ex.Message)),

            ConflictException ex => (
                HttpStatusCode.Conflict,
                BuildError(context, ex.Code, ex.Message)),

            BusinessRuleException ex => (
                HttpStatusCode.UnprocessableEntity,
                BuildError(context, ex.Code, ex.Message)),

            // 401: authentication failure (wrong credentials, expired/invalid token)
            UnauthorizedException ex => (
                HttpStatusCode.Unauthorized,
                BuildError(context, ex.Code, ex.Message)),

            // 403: authorization failure (authenticated but no permission on this resource)
            ForbiddenException ex => (
                HttpStatusCode.Forbidden,
                BuildError(context, ex.Code, ex.Message)),

            Domain.Exceptions.ValidationException ex => (
                HttpStatusCode.BadRequest,
                BuildError(context, ex.Code, ex.Message, ex.Errors)),

            DbUpdateConcurrencyException => (
                HttpStatusCode.Conflict,
                BuildError(context, "CONCURRENCY_CONFLICT",
                    "The record was modified by another request. Please retry.")),

            OperationCanceledException => (
                HttpStatusCode.RequestTimeout,
                BuildError(context, "REQUEST_CANCELLED", "The request was cancelled.")),

            _ => (
                HttpStatusCode.InternalServerError,
                BuildError(context, "INTERNAL_ERROR",
                    _env.IsDevelopment()
                        ? $"{exception.Message} | Inner: {exception.InnerException?.Message ?? "none"}"
                        : "An unexpected error occurred."))
        };

        // Structured log: include user context so incidents can be traced to a specific account
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                  ?? context.User.FindFirst("sub")?.Value
                  ?? "anonymous";

        var level = (int)statusCode >= 500 ? LogLevel.Error : LogLevel.Warning;

        _logger.Log(level, exception,
            "HTTP {StatusCode} — {Method} {Path} — {ErrorCode}: {ErrorMessage} " +
            "[User: {UserId}] [CorrelationId: {CorrelationId}]",
            (int)statusCode,
            context.Request.Method,
            context.Request.Path,
            errorResponse.Code,
            errorResponse.Message,
            userId,
            errorResponse.CorrelationId);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode  = (int)statusCode;

        await context.Response.WriteAsync(JsonSerializer.Serialize(errorResponse, _jsonOptions));
    }

    // ── Helper ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds an <see cref="ErrorResponse"/> enriched with the request's correlation ID.
    /// The correlation ID is read from <c>HttpContext.Items</c> where
    /// <see cref="CorrelationIdMiddleware"/> stored it, then falls back to
    /// <c>Activity.Current.Id</c> and finally an empty string.
    /// </summary>
    private static ErrorResponse BuildError(
        HttpContext context,
        string code,
        string message,
        IDictionary<string, string[]>? validationErrors = null)
    {
        var correlationId = context.Items[CorrelationIdMiddleware.HttpContextItem]?.ToString()
                         ?? System.Diagnostics.Activity.Current?.Id
                         ?? string.Empty;

        return new ErrorResponse(code, message, validationErrors, correlationId);
    }

    // ── Response model ────────────────────────────────────────────────────────

    private record ErrorResponse(
        string Code,
        string Message,
        IDictionary<string, string[]>? ValidationErrors,
        string CorrelationId)
    {
        public bool Success  => false;

        /// <summary>W3C Trace Context trace ID — use this when reporting issues to support.</summary>
        public string TraceId => System.Diagnostics.Activity.Current?.Id ?? string.Empty;
    }
}
