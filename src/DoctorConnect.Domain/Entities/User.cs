using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Domain.Entities;

public class User : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    /// <summary>
    /// Nullable: doctors always provide an email; patients may register with phone only.
    /// Unique when non-null (enforced via filtered DB index).
    /// </summary>
    public string? Email { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public Gender Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public UserRole Role { get; set; }
    public bool IsEmailVerified { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiryTime { get; set; }

    /// <summary>
    /// UTC timestamp of the first token issued in the current session family.
    /// Set on login/register, preserved on token refresh.
    /// Combined with <c>AbsoluteSessionExpiryDays</c> to enforce a hard
    /// session ceiling regardless of how often the token is refreshed.
    /// </summary>
    public DateTime? RefreshTokenIssuedAt { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }

    /// <summary>
    /// JSON-serialized notification preferences.
    /// Null = use system defaults (all channels enabled, French language).
    /// </summary>
    public string? NotificationPreferencesJson { get; set; }

    // Phone verification OTP stored in DB so it survives cache eviction/restarts.
    public string?   PhoneVerificationCode    { get; set; }
    public DateTime? PhoneVerificationExpiry  { get; set; }

    // Navigation
    public Doctor? Doctor { get; set; }
    public Patient? Patient { get; set; }

    public string FullName => $"{FirstName} {LastName}";
}
