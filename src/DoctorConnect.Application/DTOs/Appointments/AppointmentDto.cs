using System.ComponentModel.DataAnnotations;
using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Application.DTOs.Appointments;

// ── Request DTOs ──────────────────────────────────────────────────────────────

/// <summary>Payload for booking a new appointment.</summary>
public class CreateAppointmentRequest
{
    /// <summary>
    /// The doctor's unique identifier.
    /// </summary>
    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    [Required]
    public Guid DoctorId { get; set; }

    /// <summary>
    /// Desired appointment date and time in UTC.
    /// Must be at least 30 minutes in the future.
    /// </summary>
    /// <example>2026-04-20T09:00:00Z</example>
    [Required]
    public DateTime ScheduledAt { get; set; }

    /// <summary>
    /// Patient-supplied reason for the visit (visible to the doctor before the consultation).
    /// </summary>
    /// <example>Consultation de suivi — douleurs thoraciques légères</example>
    [MaxLength(500)]
    public string? Reason { get; set; }

    /// <summary>
    /// Whether this is the patient's first visit with this doctor.
    /// </summary>
    /// <example>false</example>
    public bool IsFirstVisit { get; set; } = false;

    /// <summary>
    /// Request a virtual (video) consultation.
    /// </summary>
    /// <example>false</example>
    public bool IsVirtual { get; set; } = false;
}

/// <summary>Partial update for a pending or confirmed appointment.</summary>
public class UpdateAppointmentRequest
{
    /// <summary>
    /// New date/time. Must be ≥ 30 min in the future and conflict-free.
    /// </summary>
    /// <example>2026-04-21T10:00:00Z</example>
    public DateTime? ScheduledAt { get; set; }

    /// <summary>Updated reason for visit.</summary>
    /// <example>Douleur thoracique persistante, aggravation depuis 48h</example>
    [MaxLength(500)]
    public string? Reason { get; set; }

    /// <summary>Doctor-added notes (only the doctor can set this field).</summary>
    /// <example>ECG normal. Suivi dans 3 semaines.</example>
    [MaxLength(2000)]
    public string? Notes { get; set; }

    /// <summary>Switch between in-person and virtual consultation.</summary>
    /// <example>true</example>
    public bool? IsVirtual { get; set; }
}

/// <summary>Payload required to cancel an appointment.</summary>
public class CancelAppointmentRequest
{
    /// <summary>
    /// Mandatory reason for cancellation.
    /// Minimum 10 characters to prevent empty cancellations.
    /// </summary>
    /// <example>Indisponibilité imprévue — urgence familiale</example>
    [Required]
    [MinLength(10, ErrorMessage = "Please provide a meaningful cancellation reason (min 10 chars).")]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>Payload to reschedule an appointment to a new date/time.</summary>
public class RescheduleAppointmentRequest
{
    /// <summary>New desired appointment date and time (UTC). Must be ≥ 30 min in the future.</summary>
    [Required]
    public DateTime NewScheduledAt { get; set; }

    /// <summary>Optional updated reason for visit.</summary>
    [MaxLength(500)]
    public string? Reason { get; set; }
}

/// <summary>Query parameters for paginated appointment lists.</summary>
public class GetAppointmentsQuery
{
    /// <summary>Page number (1-based).</summary>
    /// <example>1</example>
    public int Page { get; set; } = 1;

    /// <summary>Number of items per page (max 50).</summary>
    /// <example>10</example>
    public int PageSize { get; set; } = 10;

    /// <summary>
    /// Optional status filter.
    /// Omit to return all statuses.
    /// </summary>
    /// <example>Confirmed</example>
    public AppointmentStatus? Status { get; set; }

    public int GetValidatedPageSize() => Math.Clamp(PageSize, 1, 50);
    public int GetValidatedPage() => Math.Max(1, Page);
}

// ── Response DTOs ─────────────────────────────────────────────────────────────

/// <summary>Lightweight appointment summary for list views.</summary>
public class AppointmentSummaryDto
{
    /// <summary>Appointment unique identifier.</summary>
    /// <example>a1b2c3d4-0000-0000-0000-000000000001</example>
    public Guid Id { get; init; }

    /// <summary>Appointment start date and time (UTC).</summary>
    /// <example>2026-04-20T09:00:00Z</example>
    public DateTime ScheduledAt { get; init; }

    /// <summary>Appointment end date and time (UTC).</summary>
    /// <example>2026-04-20T09:30:00Z</example>
    public DateTime? EndTime { get; init; }

    /// <summary>
    /// Current status as integer.
    /// 0=Pending | 1=Confirmed | 2=Cancelled | 3=Completed | 4=NoShow | 5=Rescheduled
    /// </summary>
    /// <example>Confirmed</example>
    public AppointmentStatus Status { get; init; }

    /// <summary>Human-readable status label.</summary>
    /// <example>Confirmed</example>
    public string StatusLabel => Status.ToString();

    /// <summary>Whether the appointment is a virtual (video) consultation.</summary>
    /// <example>false</example>
    public bool IsVirtual { get; init; }

    /// <summary>Patient's stated reason for visit.</summary>
    /// <example>Consultation de suivi</example>
    public string? Reason { get; init; }

    /// <summary>Consultation fee in Tunisian Dinars (TND).</summary>
    /// <example>50.000</example>
    public decimal? Fee { get; init; }

    /// <summary>Assigned doctor summary.</summary>
    public DoctorSummaryDto Doctor { get; init; } = null!;
}

/// <summary>Full appointment details including patient and doctor info.</summary>
public class AppointmentDetailDto : AppointmentSummaryDto
{
    /// <summary>Doctor's private post-consultation notes.</summary>
    /// <example>ECG normal. Suivi dans 3 semaines.</example>
    public string? Notes { get; init; }

    /// <summary>Reason provided when the appointment was cancelled.</summary>
    /// <example>Indisponibilité imprévue</example>
    public string? CancellationReason { get; init; }

    /// <summary>Whether the consultation fee has been collected.</summary>
    /// <example>false</example>
    public bool IsPaid { get; init; }

    /// <summary>Whether this is the patient's first visit with this doctor.</summary>
    /// <example>false</example>
    public bool IsFirstVisit { get; init; }

    /// <summary>Video call link (only present for virtual appointments).</summary>
    /// <example>https://meet.doctorconnect.tn/room/abc123</example>
    public string? MeetingLink { get; init; }

    /// <summary>Timestamp when the doctor confirmed the appointment (UTC).</summary>
    /// <example>2026-04-15T14:00:00Z</example>
    public DateTime? ConfirmedAt { get; init; }

    /// <summary>Timestamp when the appointment was cancelled (UTC).</summary>
    public DateTime? CancelledAt { get; init; }

    /// <summary>Patient details.</summary>
    public PatientSummaryDto Patient { get; init; } = null!;
}

/// <summary>Concise doctor info embedded in appointment responses.</summary>
public class DoctorSummaryDto
{
    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    public Guid Id { get; init; }

    /// <example>Dr. Mehdi Trabelsi</example>
    public string FullName { get; init; } = string.Empty;

    /// <example>Cardiologie</example>
    public string Speciality { get; init; } = string.Empty;

    /// <example>Clinique Carthage</example>
    public string? ClinicName { get; init; }

    /// <example>Tunis</example>
    public string? City { get; init; }

    /// <example>/avatars/doctors/mehdi-trabelsi.jpg</example>
    public string? ProfilePictureUrl { get; init; }

    /// <summary>Average rating out of 5.0</summary>
    /// <example>4.8</example>
    public double AverageRating { get; init; }
}

/// <summary>Concise patient info embedded in appointment responses.</summary>
public class PatientSummaryDto
{
    /// <example>b2c3d4e5-0000-0000-0000-000000000002</example>
    public Guid Id { get; init; }

    /// <example>Amine Ben Salah</example>
    public string FullName { get; init; } = string.Empty;

    /// <example>+216 22 123 456</example>
    public string? PhoneNumber { get; init; }

    /// <example>amine.bensalah@email.com</example>
    public string? Email { get; init; }

    /// <example>0</example>
    public Domain.Enums.Gender? Gender { get; init; }

    /// <example>1990-05-15T00:00:00Z</example>
    public DateTime? DateOfBirth { get; init; }

    /// <example>A+</example>
    public string? BloodType { get; init; }

    /// <example>Pénicilline, pollen</example>
    public string? Allergies { get; init; }

    /// <example>Diabète type 2, hypertension</example>
    public string? ChronicConditions { get; init; }
}
