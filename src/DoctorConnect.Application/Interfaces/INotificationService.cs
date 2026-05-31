using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Notifications;
using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Application.Interfaces;

public interface INotificationService
{
    Task<PagedResultDto<NotificationDto>> GetMyNotificationsAsync(
        Guid userId, NotificationListQuery query,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default);

    Task MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default);

    Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Admin-initiated manual notification send (message pre-built by caller).</summary>
    Task<NotificationDto> SendAsync(SendNotificationRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// System-initiated dispatch: builds message from template and delivers via the specified channel.
    /// Used by background schedulers and appointment-event hooks.
    /// </summary>
    Task DispatchAsync(
        Guid userId,
        NotificationType type,
        NotificationChannel channel,
        Dictionary<string, string> tokens,
        Guid? appointmentId = null,
        CancellationToken cancellationToken = default);

    Task<NotificationPreferencesDto> GetPreferencesAsync(Guid userId, CancellationToken cancellationToken = default);

    Task SavePreferencesAsync(Guid userId, NotificationPreferencesDto prefs, CancellationToken cancellationToken = default);

    /// <summary>Called by FailedNotificationRetryService every 30 minutes.</summary>
    Task RetryFailedAsync(CancellationToken cancellationToken = default);

    // ── Semantic helpers (called by AppointmentService after state changes) ───

    Task NotifyAppointmentCreatedAsync(Guid appointmentId, CancellationToken cancellationToken = default);
    Task NotifyAppointmentCancelledAsync(Guid appointmentId, CancellationToken cancellationToken = default);
    Task NotifyAppointmentConfirmedAsync(Guid appointmentId, CancellationToken cancellationToken = default);
    Task NotifyAppointmentRescheduledAsync(Guid appointmentId, CancellationToken cancellationToken = default);
    Task NotifyAppointmentCompletedAsync(Guid appointmentId, CancellationToken cancellationToken = default);

    /// <summary>Notifies all admin/staff users when a new doctor account is pending verification.</summary>
    Task NotifyDoctorRegisteredAsync(string doctorName, CancellationToken cancellationToken = default);
}
