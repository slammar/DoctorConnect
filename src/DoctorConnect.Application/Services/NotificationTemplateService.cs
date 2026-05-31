using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Application.Services;

public class NotificationTemplateService : INotificationTemplateService
{
    // ── SMS templates ─────────────────────────────────────────────────────────

    private static readonly Dictionary<(NotificationType, Language), string> SmsTemplates = new()
    {
        [(NotificationType.AppointmentCreated, Language.French)] =
            "DoctorConnect: Votre RDV avec {DoctorName} est confirmé le {Date} à {Time}.",
        [(NotificationType.AppointmentCreated, Language.Arabic)] =
            "دوكتور كونيكت: تم تأكيد موعدك مع {DoctorName} يوم {Date} على الساعة {Time}.",

        [(NotificationType.AppointmentReminder, Language.French)] =
            "Rappel: RDV demain {Date} à {Time} avec {DoctorName}. Répondre ANNULER pour annuler.",
        [(NotificationType.AppointmentReminder, Language.Arabic)] =
            "تذكير: لديك موعد غداً {Date} على الساعة {Time} مع {DoctorName}.",

        [(NotificationType.AppointmentCancelled, Language.French)] =
            "Votre RDV du {Date} à {Time} a été annulé. Motif: {Reason}",
        [(NotificationType.AppointmentCancelled, Language.Arabic)] =
            "تم إلغاء موعدك يوم {Date} على الساعة {Time}. السبب: {Reason}",

        [(NotificationType.AppointmentRescheduled, Language.French)] =
            "Votre RDV a été reprogrammé au {Date} à {Time} avec {DoctorName}.",
        [(NotificationType.AppointmentRescheduled, Language.Arabic)] =
            "تم إعادة جدولة موعدك إلى {Date} على الساعة {Time} مع {DoctorName}.",

        [(NotificationType.AppointmentConfirmed, Language.French)] =
            "Dr. {DoctorName} a confirmé votre RDV du {Date} à {Time}.",
        [(NotificationType.AppointmentConfirmed, Language.Arabic)] =
            "أكد الدكتور {DoctorName} موعدك يوم {Date} على الساعة {Time}.",

        [(NotificationType.AppointmentCompleted, Language.French)] =
            "Votre consultation avec Dr. {DoctorName} du {Date} est terminée. Merci de votre confiance.",
        [(NotificationType.AppointmentCompleted, Language.Arabic)] =
            "اكتملت استشارتك مع الدكتور {DoctorName} يوم {Date}. شكراً لثقتك بنا.",

        [(NotificationType.DoctorPendingVerification, Language.French)] =
            "Nouveau médecin en attente de vérification : Dr. {DoctorName}. Veuillez examiner son dossier.",
        [(NotificationType.DoctorPendingVerification, Language.Arabic)] =
            "طبيب جديد في انتظار التحقق: دكتور {DoctorName}. يرجى مراجعة ملفه.",
    };

    private static readonly Dictionary<(NotificationType, Language), string> EmailSubjects = new()
    {
        [(NotificationType.AppointmentCreated,    Language.French)] = "Confirmation de votre rendez-vous",
        [(NotificationType.AppointmentCreated,    Language.Arabic)] = "تأكيد موعدك",
        [(NotificationType.AppointmentReminder,   Language.French)] = "Rappel: votre rendez-vous est demain",
        [(NotificationType.AppointmentReminder,   Language.Arabic)] = "تذكير: موعدك غداً",
        [(NotificationType.AppointmentCancelled,  Language.French)] = "Votre rendez-vous a été annulé",
        [(NotificationType.AppointmentCancelled,  Language.Arabic)] = "تم إلغاء موعدك",
        [(NotificationType.AppointmentRescheduled,Language.French)] = "Votre rendez-vous a été reprogrammé",
        [(NotificationType.AppointmentRescheduled,Language.Arabic)] = "تم إعادة جدولة موعدك",
        [(NotificationType.AppointmentConfirmed,  Language.French)] = "Votre rendez-vous est confirmé",
        [(NotificationType.AppointmentConfirmed,  Language.Arabic)] = "تم تأكيد موعدك",
        [(NotificationType.AppointmentCompleted,  Language.French)] = "Consultation terminée",
        [(NotificationType.AppointmentCompleted,  Language.Arabic)] = "اكتملت الاستشارة",
    };

    public string BuildSmsMessage(
        NotificationType type,
        Language language,
        Dictionary<string, string> tokens)
    {
        var key = (type, language);
        if (!SmsTemplates.TryGetValue(key, out var template))
            template = SmsTemplates.TryGetValue((type, Language.French), out var fallback)
                ? fallback
                : $"DoctorConnect notification: {type}";

        return ApplyTokens(template, tokens);
    }

    public string BuildEmailSubject(NotificationType type, Language language)
    {
        return EmailSubjects.TryGetValue((type, language), out var subject)
            ? subject
            : EmailSubjects.TryGetValue((type, Language.French), out var fallback)
                ? fallback
                : "DoctorConnect";
    }

    public string BuildEmailHtml(
        NotificationType type,
        Language language,
        Dictionary<string, string> tokens)
    {
        var body = BuildSmsMessage(type, language, tokens);
        var isRtl = language == Language.Arabic;
        var dir = isRtl ? "rtl" : "ltr";

        return $"""
            <!DOCTYPE html>
            <html lang="{(isRtl ? "ar" : "fr")}" dir="{dir}">
            <head>
              <meta charset="UTF-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1.0" />
              <title>DoctorConnect</title>
            </head>
            <body style="margin:0;padding:0;background:#f4f6f9;font-family:Arial,sans-serif;direction:{dir}">
              <table width="100%" cellpadding="0" cellspacing="0">
                <tr>
                  <td align="center" style="padding:32px 16px">
                    <table width="600" cellpadding="0" cellspacing="0" style="background:#fff;border-radius:8px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,.08)">
                      <!-- Header -->
                      <tr>
                        <td style="background:#0e9f8e;padding:24px 32px">
                          <h1 style="margin:0;color:#fff;font-size:22px;font-weight:700">DoctorConnect</h1>
                        </td>
                      </tr>
                      <!-- Body -->
                      <tr>
                        <td style="padding:32px;font-size:15px;line-height:1.6;color:#333">
                          <p style="margin:0 0 16px">{System.Net.WebUtility.HtmlEncode(body)}</p>
                        </td>
                      </tr>
                      <!-- Footer -->
                      <tr>
                        <td style="padding:16px 32px;background:#f9fafb;border-top:1px solid #eee;font-size:12px;color:#888;text-align:center">
                          DoctorConnect — {(isRtl ? "إلغاء الاشتراك" : "Se désabonner")}
                          · © {DateTime.UtcNow.Year} DoctorConnect
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }

    private static string ApplyTokens(string template, Dictionary<string, string> tokens)
    {
        foreach (var (key, value) in tokens)
            template = template.Replace($"{{{key}}}", value, StringComparison.OrdinalIgnoreCase);
        return template;
    }
}
