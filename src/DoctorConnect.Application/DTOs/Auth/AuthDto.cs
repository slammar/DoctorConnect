using System.ComponentModel.DataAnnotations;
using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Application.DTOs.Auth;

// ── Shared helpers ─────────────────────────────────────────────────────────────

/// <summary>
/// Validates Tunisian mobile phone numbers: <c>+216</c> followed by 8 digits
/// where the first subscriber digit is 2–9 (covers all current operators).
/// Examples: +21692123456 (Ooredoo), +21655987654 (Ooredoo), +21698112233 (TT).
/// </summary>
public sealed class TunisianPhoneAttribute : RegularExpressionAttribute
{
    public TunisianPhoneAttribute()
        : base(@"^\+216[2-9]\d{7}$")
    {
        ErrorMessage = "Le numéro de téléphone doit être au format tunisien : +216XXXXXXXX (ex. +21692123456).";
    }
}

// ── Registration ───────────────────────────────────────────────────────────────

/// <summary>Payload to register a new <b>Doctor</b> account.</summary>
/// <remarks>
/// Doctor accounts are created with <c>IsVerified = false</c> and require admin
/// approval before appearing in public search results.
/// </remarks>
public class RegisterDoctorRequest
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    /// <summary>Professional email — required for doctors, must be unique.</summary>
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    /// <summary>Tunisian mobile phone: +216XXXXXXXX</summary>
    [TunisianPhone]
    public string? PhoneNumber { get; set; }

    public Gender Gender { get; set; }

    /// <summary>Official medical license number issued by the Ordre des Médecins de Tunisie.</summary>
    [Required, MaxLength(50)]
    public string LicenseNumber { get; set; } = string.Empty;

    /// <summary>Must reference an existing specialty from <c>GET /api/v1/specialties</c>.</summary>
    [Required]
    public Guid SpecialtyId { get; set; }

    [Required, MaxLength(200)]
    public string ClinicName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Biography { get; set; }
}

/// <summary>Payload to register a new <b>Patient</b> account.</summary>
/// <remarks>
/// Email is optional — patients may register with a phone number only.
/// At least one of <c>Email</c> or <c>PhoneNumber</c> must be provided.
/// </remarks>
public class RegisterPatientRequest : IValidatableObject
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    /// <summary>Optional. If provided, must be unique across all accounts.</summary>
    [EmailAddress, MaxLength(256)]
    public string? Email { get; set; }

    /// <summary>Required if no email provided. Tunisian format: +216XXXXXXXX</summary>
    [TunisianPhone]
    public string? PhoneNumber { get; set; }

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public Gender Gender { get; set; }

    public DateTime? DateOfBirth { get; set; }

    /// <summary>Either Email or PhoneNumber (or both) must be supplied.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        if (string.IsNullOrWhiteSpace(Email) && string.IsNullOrWhiteSpace(PhoneNumber))
        {
            yield return new ValidationResult(
                "Vous devez fournir au moins un email ou un numéro de téléphone.",
                [nameof(Email), nameof(PhoneNumber)]);
        }
    }
}

/// <summary>Kept for backward-compatibility. Prefer <see cref="RegisterDoctorRequest"/> or <see cref="RegisterPatientRequest"/>.</summary>
public class RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [TunisianPhone]
    public string? PhoneNumber { get; set; }

    public UserRole Role { get; set; } = UserRole.Patient;
    public Gender Gender { get; set; }

    // Doctor-specific (required when Role == Doctor)
    public Guid? SpecialtyId { get; set; }

    [MaxLength(50)]
    public string? LicenseNumber { get; set; }
}

// ── Login ──────────────────────────────────────────────────────────────────────

public class LoginRequest
{
    /// <summary>
    /// Email address <b>or</b> Tunisian phone number (+216XXXXXXXX).
    /// The server auto-detects which type was supplied.
    /// </summary>
    /// <example>mehdi@clinique-carthage.tn</example>
    [Required, MaxLength(256)]
    public string Email { get; set; } = string.Empty;   // named Email for frontend compat

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class RefreshTokenRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
    /// <summary>Tunisian mobile phone number in +216XXXXXXXX format.</summary>
    [Required, TunisianPhone]
    public string PhoneNumber { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    /// <summary>Tunisian mobile phone number in +216XXXXXXXX format.</summary>
    [Required, TunisianPhone]
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>6-digit OTP received via SMS.</summary>
    [Required, StringLength(6, MinimumLength = 6), RegularExpression(@"^\d{6}$", ErrorMessage = "Le code OTP doit contenir exactement 6 chiffres.")]
    public string Otp { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    [Compare(nameof(NewPassword), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class AuthUserDto
{
    public Guid    Id                { get; init; }
    public string  Email             { get; init; } = string.Empty;
    public string  FullName          { get; init; } = string.Empty;
    public string  Role              { get; init; } = string.Empty;
    public string? PhoneNumber       { get; init; }
    public string? ProfilePictureUrl { get; init; }
}

// ── Phone Verification ─────────────────────────────────────────────────────────

/// <summary>OTP submitted to verify the user's phone number.</summary>
public class VerifyPhoneRequest
{
    /// <summary>6-digit OTP received via SMS.</summary>
    [Required, StringLength(6, MinimumLength = 6), RegularExpression(@"^\d{6}$", ErrorMessage = "Le code OTP doit contenir exactement 6 chiffres.")]
    public string Otp { get; set; } = string.Empty;
}

public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    [Compare(nameof(NewPassword), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class AuthResponse
{
    public string      AccessToken          { get; init; } = string.Empty;
    public string      RefreshToken         { get; init; } = string.Empty;
    public DateTime    AccessTokenExpiresAt { get; init; }
    public AuthUserDto User                 { get; init; } = null!;
}
