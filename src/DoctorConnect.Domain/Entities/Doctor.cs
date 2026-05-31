using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Domain.Entities;

/// <summary>
/// Doctor profile linked to a User account.
/// PK column: DoctorId. FK: UserId, SpecialtyId.
/// </summary>
public class Doctor : BaseEntity
{
    public Guid UserId { get; set; }

    /// <summary>FK to Specialties table (replaces the former Speciality enum).</summary>
    public Guid SpecialtyId { get; set; }

    /// <summary>Official medical license number. Must be UNIQUE across the system.</summary>
    public string LicenseNumber { get; set; } = string.Empty;

    public string? Biography { get; set; }
    public int YearsOfExperience { get; set; }

    public decimal ConsultationFee { get; set; }

    public string? ClinicName { get; set; }
    public string? ClinicAddress { get; set; }

    /// <summary>City stored as free text; use with index for city-scoped search.</summary>
    public string? City { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public int ConsultationDurationMinutes { get; set; } = 30;

    public bool IsAvailable { get; set; } = true;

    /// <summary>True once admin has validated the license number and documents.</summary>
    public bool IsVerified { get; set; } = false;

    /// <summary>Admin note explaining why the account was rejected. Null if approved or still pending.</summary>
    public string? RejectionNote { get; set; }

    /// <summary>UTC timestamp when admin verified (approved or rejected) this account.</summary>
    public DateTime? VerifiedAt { get; set; }

    /// <summary>
    /// Aggregate rating — updated asynchronously from reviews.
    /// Stored as decimal(3,2) for precision (0.00 – 5.00).
    /// </summary>
    public decimal Rating { get; set; } = 0m;

    public int TotalReviews { get; set; } = 0;

    /// <summary>Subscription tier stored as INT. Controls feature access.</summary>
    public SubscriptionTier SubscriptionTier { get; set; } = SubscriptionTier.Free;

    // Navigation
    public User User { get; set; } = null!;
    public Specialty Specialty { get; set; } = null!;
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<DoctorAvailability> Availabilities { get; set; } = new List<DoctorAvailability>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<PatientDocument> PatientDocuments { get; set; } = new List<PatientDocument>();
}
