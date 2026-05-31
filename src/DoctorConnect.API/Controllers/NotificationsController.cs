using System.Security.Claims;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Notifications;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;

namespace DoctorConnect.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
[Produces("application/json")]
[Tags("Notifications")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _service;

    public NotificationsController(INotificationService service)
    {
        _service = service;
    }

    /// <summary>Get my notifications (paginated)</summary>
    [HttpGet]
    [EnableRateLimiting("GlobalPolicy")]
    [SwaggerOperation(OperationId = "GetMyNotifications", Summary = "Get my notifications (paginated)")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<NotificationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyNotifications(
        [FromQuery] NotificationListQuery query,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.GetMyNotificationsAsync(userId, query, cancellationToken);

        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"]  = result.TotalPages.ToString();
        Response.Headers["X-Unread-Count"] = (await _service.GetUnreadCountAsync(userId, cancellationToken)).ToString();

        return Ok(ApiResponse<PagedResultDto<NotificationDto>>.Ok(result));
    }

    /// <summary>Mark a notification as read</summary>
    [HttpPut("{id:guid}/read")]
    [SwaggerOperation(OperationId = "MarkNotificationRead", Summary = "Mark a notification as read")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        await _service.MarkAsReadAsync(id, userId, cancellationToken);
        return Ok(ApiResponse<string?>.Ok(null, "Notification marked as read."));
    }

    /// <summary>Mark all notifications as read</summary>
    [HttpPut("read-all")]
    [SwaggerOperation(OperationId = "MarkAllNotificationsRead", Summary = "Mark all notifications as read")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        await _service.MarkAllAsReadAsync(userId, cancellationToken);
        return Ok(ApiResponse<string?>.Ok(null, "All notifications marked as read."));
    }

    // ── GET/PUT /api/v1/notifications/preferences ────────────────────────────

    /// <summary>Get my notification preferences</summary>
    [HttpGet("preferences")]
    [SwaggerOperation(OperationId = "GetNotificationPreferences")]
    [ProducesResponseType(typeof(ApiResponse<NotificationPreferencesDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPreferences(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var prefs = await _service.GetPreferencesAsync(userId, cancellationToken);
        return Ok(ApiResponse<NotificationPreferencesDto>.Ok(prefs));
    }

    /// <summary>Save my notification preferences</summary>
    [HttpPut("preferences")]
    [SwaggerOperation(OperationId = "SaveNotificationPreferences")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SavePreferences(
        [FromBody] NotificationPreferencesDto prefs,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        await _service.SavePreferencesAsync(userId, prefs, cancellationToken);
        return Ok(ApiResponse<string?>.Ok(null, "Preferences saved."));
    }

    // ── POST /api/v1/notifications/send (Admin) ───────────────────────────────

    /// <summary>Send a notification to a user (Admin only)</summary>
    [HttpPost("send")]
    [Authorize(Roles = "Admin")]
    [SwaggerOperation(OperationId = "SendNotification", Summary = "Admin: send a notification to a user")]
    [ProducesResponseType(typeof(ApiResponse<NotificationDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Send(
        [FromBody] SendNotificationRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await _service.SendAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<NotificationDto>.Ok(result, "Notification sent."));
    }

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(claim, out var userId))
            throw new UnauthorizedException("Invalid user identity in token.");

        return userId;
    }
}
