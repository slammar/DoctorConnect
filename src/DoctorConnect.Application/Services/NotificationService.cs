using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Notifications;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Exceptions;
using DoctorConnect.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace DoctorConnect.Application.Services;

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _uow;
    private readonly ISmsService _sms;
    private readonly IEmailService _email;
    private readonly INotificationTemplateService _templates;
    private readonly ISignalRNotifier _signalR;
    private readonly ILogger<NotificationService> _logger;

    private const int MaxRetries = 3;

    public NotificationService(
        IUnitOfWork uow,
        ISmsService sms,
        IEmailService email,
        INotificationTemplateService templates,
        ISignalRNotifier signalR,
        ILogger<NotificationService> logger)
    {
        _uow       = uow;
        _sms       = sms;
        _email     = email;
        _templates = templates;
        _signalR   = signalR;
        _logger    = logger;
    }

    // ── Query ─────────────────────────────────────────────────────────────────

    public async Task<PagedResultDto<NotificationDto>> GetMyNotificationsAsync(
        Guid userId, NotificationListQuery query,
        CancellationToken cancellationToken = default)
    {
        var page     = query.GetValidatedPage();
        var pageSize = query.GetValidatedPageSize();

        var items = await _uow.Notifications.GetByUserIdAsync(userId, page, pageSize, cancellationToken);
        var total = await _uow.Notifications.CountAsync(n => n.UserId == userId, cancellationToken);

        // Client-side filters for unread/type (small result sets — repository already paginates)
        var filtered = items.AsEnumerable();
        if (query.UnreadOnly == true)
            filtered = filtered.Where(n => !n.IsRead);
        if (query.Type.HasValue)
            filtered = filtered.Where(n => n.Type == query.Type.Value);

        var dtos = filtered.Select(ToDto).ToList();
        return PagedResultDto<NotificationDto>.Create(dtos, total, page, pageSize);
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default)
        => await _uow.Notifications.CountUnreadAsync(userId, cancellationToken);

    // ── Mark read ──────────────────────────────────────────────────────────────

    public async Task MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default)
    {
        var notification = await _uow.Notifications.GetByIdAsync(notificationId, cancellationToken)
            ?? throw new NotFoundException("Notification", notificationId);

        if (notification.UserId != userId)
            throw new UnauthorizedException("You do not have access to this notification.");

        if (notification.IsRead)
            return;

        notification.IsRead  = true;
        notification.ReadAt  = DateTime.UtcNow;
        _uow.Notifications.Update(notification);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var unread = await _uow.Notifications.FindAsync(
            n => n.UserId == userId && !n.IsRead, cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAt = now;
            _uow.Notifications.Update(n);
        }

        if (unread.Count > 0)
            await _uow.SaveChangesAsync(cancellationToken);
    }

    // ── Admin send (message pre-built) ────────────────────────────────────────

    public async Task<NotificationDto> SendAsync(
        SendNotificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var notification = new Domain.Entities.Notification
        {
            UserId        = request.UserId,
            AppointmentId = request.AppointmentId,
            Type          = request.Type,
            Channel       = request.Channel,
            Message       = request.Message,
        };

        await _uow.Notifications.AddAsync(notification, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        await ExecuteDeliveryAsync(notification, request.UserId, cancellationToken);

        return ToDto(notification);
    }

    // ── System dispatch (template-driven) ────────────────────────────────────

    public async Task DispatchAsync(
        Guid userId,
        NotificationType type,
        NotificationChannel channel,
        Dictionary<string, string> tokens,
        Guid? appointmentId = null,
        CancellationToken cancellationToken = default)
    {
        var prefs = await GetPreferencesAsync(userId, cancellationToken);
        var lang  = prefs.Language;

        var message = _templates.BuildSmsMessage(type, lang, tokens);

        var notification = new Domain.Entities.Notification
        {
            UserId        = userId,
            AppointmentId = appointmentId,
            Type          = type,
            Channel       = channel,
            Message       = message,
        };

        await _uow.Notifications.AddAsync(notification, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        await ExecuteDeliveryAsync(notification, userId, cancellationToken);
    }

    // ── Preferences ───────────────────────────────────────────────────────────

    public async Task<NotificationPreferencesDto> GetPreferencesAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken);
        return NotificationPreferencesDto.FromJson(user?.NotificationPreferencesJson);
    }

    public async Task SavePreferencesAsync(
        Guid userId, NotificationPreferencesDto prefs, CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        user.NotificationPreferencesJson = prefs.ToJson();
        _uow.Users.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    // ── Retry failed notifications (called by FailedNotificationRetryService) ─

    public async Task RetryFailedAsync(CancellationToken cancellationToken = default)
    {
        var failed = await _uow.Notifications.GetPendingRetriableAsync(MaxRetries, cancellationToken);
        if (failed.Count == 0) return;

        _logger.LogInformation("Retry job: {Count} failed notifications to retry.", failed.Count);

        foreach (var notification in failed)
            await ExecuteDeliveryAsync(notification, notification.UserId, cancellationToken);
    }

    // ── Semantic helpers ──────────────────────────────────────────────────────

    public async Task NotifyAppointmentCreatedAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        var appt = await _uow.Appointments.GetWithDetailsAsync(appointmentId, cancellationToken);
        if (appt is null) return;
        var tokens = BuildAppointmentTokens(appt);

        // Patient: "Votre RDV avec Dr. X est confirmé le …"
        await DispatchAsync(appt.PatientId, NotificationType.AppointmentCreated, NotificationChannel.InApp, tokens, appointmentId, cancellationToken);

        // Doctor: "Nouveau RDV: {PatientName} le {Date} à {Time}"
        if (appt.Doctor?.UserId is Guid doctorUserId)
            await DispatchDirectAsync(doctorUserId, NotificationType.AppointmentCreated,
                NotificationChannel.InApp,
                $"Nouveau rendez-vous : {appt.Patient.FullName} le {tokens["Date"]} à {tokens["Time"]}.",
                appointmentId, cancellationToken);
    }

    public async Task NotifyAppointmentCancelledAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        var appt = await _uow.Appointments.GetWithDetailsAsync(appointmentId, cancellationToken);
        if (appt is null) return;
        var tokens = BuildAppointmentTokens(appt);
        tokens["Reason"] = appt.CancellationReason ?? "Non spécifié";

        // Patient
        await DispatchAsync(appt.PatientId, NotificationType.AppointmentCancelled, NotificationChannel.InApp, tokens, appointmentId, cancellationToken);

        // Doctor
        if (appt.Doctor?.UserId is Guid doctorUserId)
            await DispatchDirectAsync(doctorUserId, NotificationType.AppointmentCancelled,
                NotificationChannel.InApp,
                $"RDV annulé : {appt.Patient.FullName} le {tokens["Date"]} à {tokens["Time"]}. Motif : {tokens["Reason"]}",
                appointmentId, cancellationToken);
    }

    public async Task NotifyAppointmentConfirmedAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        var appt = await _uow.Appointments.GetWithDetailsAsync(appointmentId, cancellationToken);
        if (appt is null) return;
        var tokens = BuildAppointmentTokens(appt);

        // Patient: "Dr. X a confirmé votre RDV"
        await DispatchAsync(appt.PatientId, NotificationType.AppointmentConfirmed, NotificationChannel.InApp, tokens, appointmentId, cancellationToken);
    }

    public async Task NotifyAppointmentRescheduledAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        var appt = await _uow.Appointments.GetWithDetailsAsync(appointmentId, cancellationToken);
        if (appt is null) return;
        var tokens = BuildAppointmentTokens(appt);

        // Patient
        await DispatchAsync(appt.PatientId, NotificationType.AppointmentRescheduled, NotificationChannel.InApp, tokens, appointmentId, cancellationToken);

        // Doctor
        if (appt.Doctor?.UserId is Guid doctorUserId)
            await DispatchDirectAsync(doctorUserId, NotificationType.AppointmentRescheduled,
                NotificationChannel.InApp,
                $"RDV reprogrammé : {appt.Patient.FullName} — nouvelle date le {tokens["Date"]} à {tokens["Time"]}.",
                appointmentId, cancellationToken);
    }

    public async Task NotifyAppointmentCompletedAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        var appt = await _uow.Appointments.GetWithDetailsAsync(appointmentId, cancellationToken);
        if (appt is null) return;
        var tokens = BuildAppointmentTokens(appt);

        // Patient
        await DispatchAsync(appt.PatientId, NotificationType.AppointmentCompleted, NotificationChannel.InApp, tokens, appointmentId, cancellationToken);

        // Doctor
        if (appt.Doctor?.UserId is Guid doctorUserId)
            await DispatchDirectAsync(doctorUserId, NotificationType.AppointmentCompleted,
                NotificationChannel.InApp,
                $"Consultation terminée : {appt.Patient.FullName} le {tokens["Date"]}.",
                appointmentId, cancellationToken);
    }

    public async Task NotifyDoctorRegisteredAsync(string doctorName, CancellationToken cancellationToken = default)
    {
        var admins = await _uow.Users.FindAsync(
            u => (u.Role == UserRole.Admin || u.Role == UserRole.Staff) && u.IsActive,
            cancellationToken);

        var tokens = new Dictionary<string, string> { ["DoctorName"] = doctorName };

        foreach (var admin in admins)
        {
            try
            {
                await DispatchAsync(admin.Id, NotificationType.DoctorPendingVerification,
                    NotificationChannel.InApp, tokens, null, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to notify admin {AdminId} of new doctor registration.", admin.Id);
            }
        }
    }

    // Dispatch with a pre-built message — used when the recipient needs a different
    // message than the template-generated one (e.g. doctor vs patient wording).
    private async Task DispatchDirectAsync(
        Guid userId,
        NotificationType type,
        NotificationChannel channel,
        string message,
        Guid? appointmentId = null,
        CancellationToken cancellationToken = default)
    {
        var notification = new Domain.Entities.Notification
        {
            UserId        = userId,
            AppointmentId = appointmentId,
            Type          = type,
            Channel       = channel,
            Message       = message,
        };

        await _uow.Notifications.AddAsync(notification, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await ExecuteDeliveryAsync(notification, userId, cancellationToken);
    }

    private static Dictionary<string, string> BuildAppointmentTokens(Domain.Entities.Appointment a)
    {
        var doctorName = a.Doctor?.User is { } u ? $"Dr. {u.FirstName} {u.LastName}" : "le médecin";
        return new Dictionary<string, string>
        {
            ["DoctorName"] = doctorName,
            ["Date"]       = a.AppointmentDate.ToString("dd/MM/yyyy"),
            ["Time"]       = a.StartTime.ToString("HH:mm"),
        };
    }

    // ── Delivery execution with retry + tracking ──────────────────────────────

    private async Task ExecuteDeliveryAsync(
        Domain.Entities.Notification notification,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken);
        var prefs = NotificationPreferencesDto.FromJson(user?.NotificationPreferencesJson);

        var sent = await SendWithRetryAsync(notification, user, prefs, cancellationToken);

        if (sent)
        {
            notification.IsSent = true;
            notification.SentAt = DateTime.UtcNow;
        }

        _uow.Notifications.Update(notification);
        await _uow.SaveChangesAsync(cancellationToken);

        // Always broadcast via SignalR so the notification bell updates in real-time
        try
        {
            await _signalR.SendToUserAsync(userId.ToString(), ToDto(notification), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SignalR broadcast failed for notification {Id}.", notification.Id);
        }
    }

    private async Task<bool> SendWithRetryAsync(
        Domain.Entities.Notification notification,
        Domain.Entities.User? user,
        NotificationPreferencesDto prefs,
        CancellationToken cancellationToken)
    {
        // SMS: ISmsService.SendWithRetryAsync handles retries internally
        if (notification.Channel == NotificationChannel.SMS)
        {
            var sent = await DispatchToChannelAsync(notification, user, prefs, cancellationToken);
            notification.RetryCount = 0;
            return sent;
        }

        for (int attempt = 1; attempt <= MaxRetries; attempt++)
        {
            try
            {
                var sent = await DispatchToChannelAsync(notification, user, prefs, cancellationToken);
                notification.RetryCount = attempt - 1;
                return sent;
            }
            catch (Exception ex)
            {
                notification.RetryCount    = attempt;
                notification.FailureReason = ex.Message;

                _logger.LogWarning(ex,
                    "Notification {Id} send attempt {Attempt}/{Max} failed.",
                    notification.Id, attempt, MaxRetries);

                if (attempt < MaxRetries)
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), cancellationToken);
            }
        }

        _logger.LogError(
            "Notification {Id} permanently failed after {Max} attempts: {Reason}",
            notification.Id, MaxRetries, notification.FailureReason);
        return false;
    }

    private async Task<bool> DispatchToChannelAsync(
        Domain.Entities.Notification notification,
        Domain.Entities.User? user,
        NotificationPreferencesDto prefs,
        CancellationToken cancellationToken)
    {
        switch (notification.Channel)
        {
            case NotificationChannel.SMS when prefs.SmsEnabled:
                var phone = user?.PhoneNumber;
                if (!string.IsNullOrWhiteSpace(phone))
                {
                    var result = await _sms.SendWithRetryAsync(phone, notification.Message, cancellationToken: cancellationToken);
                    if (!result.IsSuccess)
                        notification.FailureReason = result.ErrorMessage;
                    return result.IsSuccess;
                }
                return false;

            case NotificationChannel.Email when prefs.EmailEnabled:
                var emailAddr = user?.Email;
                if (!string.IsNullOrWhiteSpace(emailAddr))
                {
                    var lang    = prefs.Language;
                    var html    = _templates.BuildEmailHtml(notification.Type, lang, new());
                    var subject = _templates.BuildEmailSubject(notification.Type, lang);
                    await _email.SendAsync(new EmailMessage
                    {
                        ToEmail       = emailAddr,
                        ToName        = user?.FullName,
                        Subject       = subject,
                        HtmlBody      = html,
                        PlainTextBody = notification.Message,
                    }, cancellationToken);
                    return true;
                }
                return false;

            case NotificationChannel.InApp:
            case NotificationChannel.Push:
                return true;

            default:
                return false;
        }
    }

    // ── Mapping ───────────────────────────────────────────────────────────────

    private static NotificationDto ToDto(Domain.Entities.Notification n) => new()
    {
        Id            = n.Id,
        Type          = n.Type,
        Channel       = n.Channel,
        Message       = n.Message,
        IsRead        = n.IsRead,
        ReadAt        = n.ReadAt,
        IsSent        = n.IsSent,
        SentAt        = n.SentAt,
        CreatedAt     = n.CreatedAt,
        AppointmentId = n.AppointmentId
    };
}
