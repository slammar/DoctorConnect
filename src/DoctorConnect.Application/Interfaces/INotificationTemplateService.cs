using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Application.Interfaces;

public interface INotificationTemplateService
{
    /// <summary>
    /// Builds a plain-text SMS message for the given notification type and language.
    /// Tokens: {DoctorName}, {Date}, {Time}, {Reason}
    /// </summary>
    string BuildSmsMessage(
        NotificationType type,
        Language language,
        Dictionary<string, string> tokens);

    /// <summary>
    /// Builds an HTML email body for the given notification type and language.
    /// </summary>
    string BuildEmailHtml(
        NotificationType type,
        Language language,
        Dictionary<string, string> tokens);

    /// <summary>Returns a localised email subject line.</summary>
    string BuildEmailSubject(NotificationType type, Language language);
}
