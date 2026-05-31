using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Application.DTOs.Notifications;

public class NotificationDto
{
    public Guid Id { get; init; }
    public NotificationType Type { get; init; }
    public string TypeLabel => Type.ToString();
    public NotificationChannel Channel { get; init; }
    public string ChannelLabel => Channel.ToString();
    public string Message { get; init; } = string.Empty;
    public bool IsRead { get; init; }
    public DateTime? ReadAt { get; init; }
    public bool IsSent { get; init; }
    public DateTime? SentAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public Guid? AppointmentId { get; init; }
}

public class SendNotificationRequest
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    public NotificationType Type { get; set; }

    [Required]
    public NotificationChannel Channel { get; set; }

    [Required, MaxLength(2000)]
    public string Message { get; set; } = string.Empty;

    public Guid? AppointmentId { get; set; }
}

public class NotificationListQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public bool? UnreadOnly { get; set; }
    public NotificationType? Type { get; set; }
    public int GetValidatedPageSize() => Math.Clamp(PageSize, 1, 50);
    public int GetValidatedPage() => Math.Max(1, Page);
}

/// <summary>Persisted per-user notification preferences.</summary>
public class NotificationPreferencesDto
{
    public bool SmsEnabled    { get; set; } = true;
    public bool EmailEnabled  { get; set; } = true;
    public bool InAppEnabled  { get; set; } = true;
    public bool MuteSound     { get; set; } = false;
    public Language Language  { get; set; } = Language.French;

    private static readonly JsonSerializerOptions _jsonOpts =
        new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static NotificationPreferencesDto FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new NotificationPreferencesDto();
        try { return JsonSerializer.Deserialize<NotificationPreferencesDto>(json, _jsonOpts) ?? new(); }
        catch { return new NotificationPreferencesDto(); }
    }

    public string ToJson() => JsonSerializer.Serialize(this, _jsonOpts);
}
