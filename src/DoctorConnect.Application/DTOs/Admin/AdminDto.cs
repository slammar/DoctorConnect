using System.ComponentModel.DataAnnotations;
using DoctorConnect.Application.DTOs.Auth;
using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Application.DTOs.Admin;

/// <summary>Doctor awaiting admin verification.</summary>
public class PendingDoctorDto
{
    public Guid   DoctorId      { get; init; }
    public Guid   UserId        { get; init; }
    public string FullName      { get; init; } = string.Empty;
    public string Email         { get; init; } = string.Empty;
    public string? PhoneNumber  { get; init; }
    public string LicenseNumber { get; init; } = string.Empty;
    public string SpecialtyFr   { get; init; } = string.Empty;
    public string ClinicName    { get; init; } = string.Empty;
    public string? City         { get; init; }
    public string? Biography    { get; init; }
    public DateTime RegisteredAt { get; init; }
}

/// <summary>Admin-initiated doctor account creation (User + Doctor profile in one request).</summary>
public class AdminCreateDoctorRequest
{
    // ── User fields ────────────────────────────────────────────────────────────
    [Required, MaxLength(100)] public string FirstName { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string LastName  { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    [TunisianPhone] public string? PhoneNumber { get; set; }
    public Gender Gender { get; set; }

    // ── Doctor fields ──────────────────────────────────────────────────────────
    [Required] public Guid SpecialtyId { get; set; }

    [Required, MaxLength(50)]
    public string LicenseNumber { get; set; } = string.Empty;

    [MaxLength(2000)] public string? Bio             { get; set; }
    [MaxLength(200)]  public string? ClinicName      { get; set; }
    [MaxLength(500)]  public string? ClinicAddress   { get; set; }
    [MaxLength(100)]  public string? City            { get; set; }

    [Range(0.01, 10_000, ErrorMessage = "Le tarif doit être compris entre 0,01 et 10 000 TND.")]
    public decimal ConsultationFee              { get; set; }
    [Range(1, 480, ErrorMessage = "La durée de consultation doit être entre 1 et 480 minutes.")]
    public int     ConsultationDurationMinutes  { get; set; } = 30;
    [Range(0, 60, ErrorMessage = "Les années d'expérience doivent être comprises entre 0 et 60.")]
    public int     YearsOfExperience            { get; set; }
    public bool    IsAvailable                  { get; set; } = false;
    public double? Latitude                     { get; set; }
    public double? Longitude                    { get; set; }
}

/// <summary>Request body for verifying or rejecting a doctor.</summary>
public class VerifyDoctorRequest
{
    /// <summary>True = approve; false = reject (suspends account).</summary>
    [Required]
    public bool Approve { get; set; }

    /// <summary>Optional admin note (required when rejecting).</summary>
    [MaxLength(500)]
    public string? Note { get; set; }
}
