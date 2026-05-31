using System.ComponentModel.DataAnnotations;
using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Application.DTOs.Doctors;

// ── Query ──────────────────────────────────────────────────────────────────────

/// <summary>Query parameters for doctor search.</summary>
public class SearchDoctorsQuery
{
    /// <example>1</example>
    public int Page { get; set; } = 1;

    /// <example>12</example>
    public int PageSize { get; set; } = 12;

    /// <summary>
    /// Alias for <see cref="PageSize"/> — matches the <c>?limit=N</c> convention.
    /// When provided, takes precedence over <c>pageSize</c>.
    /// </summary>
    /// <example>20</example>
    public int? Limit { get; set; }

    /// <summary>Filter by specialty ID (preferred over <see cref="Specialty"/> name).</summary>
    public Guid? SpecialtyId { get; set; }

    /// <summary>
    /// Filter by specialty name (NameFr, NameAr, or code).
    /// Resolved to an ID in the service layer. Ignored when <see cref="SpecialtyId"/> is set.
    /// </summary>
    /// <example>Cardiologie</example>
    public string? Specialty { get; set; }

    /// <summary>Filter by city (case-insensitive, accent-insensitive exact match).</summary>
    /// <example>Tunis</example>
    public string? City { get; set; }

    /// <summary>Search by doctor name or clinic name (partial match).</summary>
    /// <example>Trabelsi</example>
    public string? Name { get; set; }

    /// <summary>
    /// Filter to doctors who have at least one availability window on this date.
    /// ISO 8601 date (yyyy-MM-dd). Does not guarantee remaining free slots.
    /// </summary>
    /// <example>2025-10-15</example>
    public DateOnly? Date { get; set; }

    /// <summary>Minimum average rating (0–5). Applied in SQL.</summary>
    /// <example>4.0</example>
    public double? MinRating { get; set; }

    /// <summary>
    /// Caller latitude for distance calculation and <see cref="DoctorSortBy.Distance"/> sort.
    /// </summary>
    /// <example>36.8188</example>
    public double? Latitude { get; set; }

    /// <summary>
    /// Caller longitude for distance calculation and <see cref="DoctorSortBy.Distance"/> sort.
    /// </summary>
    /// <example>10.1658</example>
    public double? Longitude { get; set; }

    /// <summary>
    /// Sort order. Default: <see cref="DoctorSortBy.Rating"/>.
    /// <see cref="DoctorSortBy.Distance"/> requires <c>latitude</c> and <c>longitude</c>;
    /// falls back to Rating when coordinates are missing.
    /// </summary>
    public DoctorSortBy SortBy { get; set; } = DoctorSortBy.Rating;

    /// <summary>Filter to doctors accepting virtual consultations (reserved — not yet in domain).</summary>
    public bool? IsVirtual { get; set; }

    public int GetValidatedPageSize() => Math.Clamp(Limit ?? PageSize, 1, 50);
    public int GetValidatedPage()     => Math.Max(1, Page);
}

// ── Response DTOs ──────────────────────────────────────────────────────────────

/// <summary>Lightweight doctor summary for list views.</summary>
public class DoctorSummaryDto
{
    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    public Guid Id { get; init; }

    /// <example>Dr. Mehdi Trabelsi</example>
    public string FullName { get; init; } = string.Empty;

    /// <summary>Specialty name in French.</summary>
    /// <example>Cardiologie</example>
    public string Speciality { get; init; } = string.Empty;

    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    public Guid SpecialtyId { get; init; }

    /// <example>TN-CARDIO-00123</example>
    public string LicenseNumber { get; init; } = string.Empty;

    /// <example>Tunis</example>
    public string? City { get; init; }

    /// <example>Clinique Carthage</example>
    public string? ClinicName { get; init; }

    /// <summary>Consultation fee in TND.</summary>
    /// <example>50.000</example>
    public decimal ConsultationFee { get; init; }

    /// <summary>Average rating (0–5).</summary>
    /// <example>4.8</example>
    public double AverageRating { get; init; }

    public bool IsVerified { get; init; }
    public bool IsAvailable { get; init; }

    public string SubscriptionTier { get; init; } = string.Empty;

    /// <example>/avatars/doctors/mehdi-trabelsi.jpg</example>
    public string? ProfilePictureUrl { get; init; }

    /// <example>Cardiologue avec 15 ans d'expérience au CHU Tunis.</example>
    public string? Bio { get; init; }

    /// <example>12</example>
    public int YearsOfExperience { get; init; }

    /// <summary>
    /// Straight-line distance from the search coordinates in km (Haversine formula).
    /// <c>null</c> when <c>latitude</c>/<c>longitude</c> were not provided in the query,
    /// or when the doctor has no recorded coordinates.
    /// </summary>
    /// <example>3.4</example>
    public double? DistanceKm { get; init; }
}

/// <summary>Full doctor profile including availability schedule.</summary>
public class DoctorDetailDto : DoctorSummaryDto
{
    /// <summary>The User account ID that owns this doctor profile (matches JWT sub claim).</summary>
    public Guid UserId { get; init; }

    /// <example>+216 22 123 456</example>
    public string? PhoneNumber { get; init; }

    /// <example>Avenue Habib Bourguiba, Tunis 1001</example>
    public string? Address { get; init; }

    /// <summary>Weekly availability schedule.</summary>
    public IReadOnlyList<DoctorAvailabilityDto> WorkingHours { get; init; } = [];

    /// <example>142</example>
    public int TotalReviews { get; init; }

    /// <summary>Duration of one consultation slot in minutes (e.g., 30).</summary>
    public int ConsultationDurationMinutes { get; init; }

    /// <summary>
    /// Available and booked slots for today (UTC date).
    /// Computed fresh on every request — not cached.
    /// Empty when the doctor has no working hours today.
    /// </summary>
    public IReadOnlyList<TimeSlotDto> TodayAvailableSlots { get; set; } = [];
}

/// <summary>A single day-of-week availability slot (used in public DoctorDetailDto.WorkingHours).</summary>
public class DoctorAvailabilityDto
{
    /// <summary>Database ID of this availability slot.</summary>
    public Guid Id { get; init; }

    /// <summary>0 = Sunday … 6 = Saturday (mirrors JS Date.getDay()).</summary>
    /// <example>1</example>
    public int DayOfWeek { get; init; }

    /// <summary>Start time in "HH:mm" format (24h UTC).</summary>
    /// <example>09:00</example>
    public string StartTime { get; init; } = string.Empty;

    /// <summary>End time in "HH:mm" format (24h UTC).</summary>
    /// <example>17:00</example>
    public string EndTime { get; init; } = string.Empty;

    /// <summary>Consultation slot duration in minutes.</summary>
    /// <example>30</example>
    public int SlotDurationMinutes { get; init; }

    public bool IsActive { get; init; }
}

// ── Schedule management ────────────────────────────────────────────────────────

/// <summary>Full weekly schedule returned to doctor owners.</summary>
public class ScheduleDto
{
    public Guid DoctorId { get; init; }

    /// <summary>Duration of each consultation slot in minutes.</summary>
    public int ConsultationDurationMinutes { get; init; }

    /// <summary>All recurring availability windows, ordered by day then start time.</summary>
    public IReadOnlyList<DoctorAvailabilityDto> Slots { get; init; } = [];

    /// <summary>UTC timestamp when the schedule was last modified.</summary>
    public DateTime? LastUpdatedAt { get; init; }
}

/// <summary>
/// Request body to create or update a single availability window.
/// Overlap with an existing active window on the same day is rejected (422).
/// </summary>
public class ScheduleSlotRequest : IValidatableObject
{
    /// <summary>0 = Sunday … 6 = Saturday.</summary>
    [Required]
    [Range(0, 6, ErrorMessage = "DayOfWeek doit être compris entre 0 (Dimanche) et 6 (Samedi).")]
    public int DayOfWeek { get; set; }

    /// <summary>Window open time in 24h "HH:mm" format (UTC).</summary>
    /// <example>09:00</example>
    [Required]
    [RegularExpression(@"^([01][0-9]|2[0-3]):[0-5][0-9]$",
        ErrorMessage = "StartTime doit être au format HH:mm (ex. 09:00).")]
    public string StartTime { get; set; } = string.Empty;

    /// <summary>Window close time in 24h "HH:mm" format (UTC).</summary>
    /// <example>17:00</example>
    [Required]
    [RegularExpression(@"^([01][0-9]|2[0-3]):[0-5][0-9]$",
        ErrorMessage = "EndTime doit être au format HH:mm (ex. 17:00).")]
    public string EndTime { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        if (TimeOnly.TryParse(StartTime, out var start)
            && TimeOnly.TryParse(EndTime, out var end)
            && end <= start)
        {
            yield return new ValidationResult(
                "EndTime doit être postérieure à StartTime.",
                [nameof(StartTime), nameof(EndTime)]);
        }
    }
}

/// <summary>
/// Replaces the doctor's entire weekly schedule atomically.
/// All existing slots are soft-deleted and the supplied list takes their place.
/// </summary>
public class SetScheduleRequest : IValidatableObject
{
    /// <summary>New list of availability windows (may be empty to clear the schedule).</summary>
    [Required]
    public List<ScheduleSlotRequest> Slots { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        // Detect duplicates: same day + overlapping times in the request itself
        var parsed = Slots
            .Where(s => TimeOnly.TryParse(s.StartTime, out _) && TimeOnly.TryParse(s.EndTime, out _))
            .Select(s => (
                Day:   s.DayOfWeek,
                Start: TimeOnly.Parse(s.StartTime),
                End:   TimeOnly.Parse(s.EndTime)))
            .ToList();

        for (int i = 0; i < parsed.Count; i++)
        {
            for (int j = i + 1; j < parsed.Count; j++)
            {
                var a = parsed[i];
                var b = parsed[j];
                if (a.Day == b.Day && a.Start < b.End && a.End > b.Start)
                {
                    yield return new ValidationResult(
                        $"Chevauchement détecté le jour {a.Day} entre {a.Start:HH:mm}–{a.End:HH:mm} et {b.Start:HH:mm}–{b.End:HH:mm}.",
                        [nameof(Slots)]);
                    yield break;
                }
            }
        }
    }
}

// ── Update Profile ─────────────────────────────────────────────────────────────

/// <summary>
/// Fields a doctor is allowed to self-update.
/// All properties are nullable — only non-null values are applied (PATCH semantics).
/// </summary>
public class UpdateDoctorRequest
{
    /// <summary>Short professional bio displayed on the public profile. Max 2000 chars.</summary>
    [MaxLength(2000, ErrorMessage = "La biographie ne peut pas dépasser 2000 caractères.")]
    public string? Bio { get; set; }

    /// <example>Clinique Carthage</example>
    [MaxLength(200, ErrorMessage = "Le nom de la clinique ne peut pas dépasser 200 caractères.")]
    public string? ClinicName { get; set; }

    /// <example>Avenue Habib Bourguiba, Tunis 1001</example>
    [MaxLength(500, ErrorMessage = "L'adresse ne peut pas dépasser 500 caractères.")]
    public string? ClinicAddress { get; set; }

    /// <example>Tunis</example>
    [MaxLength(100, ErrorMessage = "La ville ne peut pas dépasser 100 caractères.")]
    public string? City { get; set; }

    /// <summary>Consultation fee in TND. Must be greater than zero and at most 10 000.</summary>
    [Range(0.01, 10_000, ErrorMessage = "Le tarif doit être compris entre 0,01 et 10 000 TND.")]
    public decimal? ConsultationFee { get; set; }

    /// <summary>Duration of one consultation in minutes. Allowed: 15, 30, 45, 60.</summary>
    [Range(1, 480, ErrorMessage = "La durée de consultation doit être entre 1 et 480 minutes.")]
    public int? ConsultationDurationMinutes { get; set; }

    /// <summary>Set to false to temporarily hide the doctor from search results.</summary>
    public bool? IsAvailable { get; set; }

    /// <example>12</example>
    [Range(0, 60, ErrorMessage = "Les années d'expérience doivent être comprises entre 0 et 60.")]
    public int? YearsOfExperience { get; set; }

    [Range(-90.0, 90.0, ErrorMessage = "La latitude doit être comprise entre -90 et 90.")]
    public double? Latitude { get; set; }

    [Range(-180.0, 180.0, ErrorMessage = "La longitude doit être comprise entre -180 et 180.")]
    public double? Longitude { get; set; }
}

// ── Statistics ─────────────────────────────────────────────────────────────────

/// <summary>Aggregate statistics visible only to the doctor owning the profile.</summary>
public class DoctorStatisticsDto
{
    /// <summary>Total appointments ever (all statuses).</summary>
    public int TotalAppointments { get; init; }

    /// <summary>Completed consultations.</summary>
    public int CompletedAppointments { get; init; }

    /// <summary>Pending + Confirmed appointments (upcoming).</summary>
    public int UpcomingAppointments { get; init; }

    /// <summary>Cancelled + NoShow appointments.</summary>
    public int CancelledAppointments { get; init; }

    /// <summary>Sum of paid fees in TND.</summary>
    public decimal TotalRevenue { get; init; }

    /// <summary>Average rating (0–5). Decimal precision: 2.</summary>
    public decimal AverageRating { get; init; }

    /// <summary>Total number of patient reviews.</summary>
    public int TotalReviews { get; init; }
}

// ── Blocked Times ──────────────────────────────────────────────────────────────

/// <summary>Request to mark a date/time range as unavailable (vacation, emergency, etc.).</summary>
public class BlockedTimeRequest : IValidatableObject
{
    /// <summary>Block start (UTC). ISO 8601 format.</summary>
    /// <example>2026-07-01T08:00:00Z</example>
    [Required]
    public DateTime StartUtc { get; set; }

    /// <summary>Block end (UTC, exclusive). Must be after StartUtc.</summary>
    /// <example>2026-07-14T18:00:00Z</example>
    [Required]
    public DateTime EndUtc { get; set; }

    /// <example>Congé annuel</example>
    [MaxLength(500)]
    public string? Reason { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        if (EndUtc <= StartUtc)
            yield return new ValidationResult(
                "EndUtc doit être postérieure à StartUtc.",
                [nameof(EndUtc)]);
    }
}

/// <summary>A confirmed blocked time range.</summary>
public class BlockedTimeDto
{
    public Guid Id { get; init; }
    public Guid DoctorId { get; init; }

    /// <example>2026-07-01T08:00:00Z</example>
    public DateTime StartUtc { get; init; }

    /// <example>2026-07-14T18:00:00Z</example>
    public DateTime EndUtc { get; init; }

    /// <example>Congé annuel</example>
    public string? Reason { get; init; }

    public DateTime CreatedAt { get; init; }
}

// ── Time Slot ──────────────────────────────────────────────────────────────────

/// <summary>Query parameters for fetching available slots on a specific date.</summary>
public class GetAvailableSlotsQuery
{
    /// <summary>Date for which to return slots (ISO 8601, e.g. 2026-05-20).</summary>
    [Required]
    public DateOnly? Date { get; set; }
}

/// <summary>One bookable (or already booked) time slot on a given day.</summary>
public class TimeSlotDto
{
    /// <summary>Slot start in "HH:mm" format (UTC).</summary>
    /// <example>09:00</example>
    public string StartTime { get; init; } = string.Empty;

    /// <summary>Slot end in "HH:mm" format (UTC).</summary>
    /// <example>09:30</example>
    public string EndTime { get; init; } = string.Empty;

    /// <summary>True if the slot has not been booked and is not in a blocked range.</summary>
    public bool IsAvailable { get; init; }

    /// <summary>True when the slot already has a confirmed or pending appointment.</summary>
    public bool IsBooked { get; init; }

    /// <summary>True when the slot falls inside a doctor-defined blocked-time range.</summary>
    public bool IsBlocked { get; init; }

    /// <summary>True when the slot start time is before the current UTC moment.</summary>
    public bool IsPast { get; init; }
}

// ── Schedule Template ──────────────────────────────────────────────────────────

/// <summary>Request body for applying a predefined schedule template.</summary>
public class ApplyTemplateRequest
{
    /// <summary>
    /// The predefined template to apply.
    /// 0 = StandardWorkweek (Mon–Fri 08–17)
    /// 1 = SplitShift (Mon–Fri 08–12 / 14–18)
    /// 2 = WeekendClinic (Sat–Sun 09–13)
    /// 3 = MorningOnly (Mon–Sat 08–12)
    /// 4 = EveningOnly (Mon–Fri 17–21)
    /// </summary>
    [Required]
    [Range(0, 4, ErrorMessage = "Le modèle doit être compris entre 0 et 4.")]
    public int Template { get; set; }
}

// ── Specialty DTO ──────────────────────────────────────────────────────────────

/// <summary>Medical specialty reference data.</summary>
public class SpecialtyDto
{
    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    public Guid Id { get; init; }

    /// <example>CARDIO</example>
    public string Code { get; init; } = string.Empty;

    /// <example>Cardiologie</example>
    public string NameFr { get; init; } = string.Empty;

    /// <example>قلب وأوعية دموية</example>
    public string NameAr { get; init; } = string.Empty;

    /// <example>/icons/specialties/cardio.svg</example>
    public string? IconUrl { get; init; }

    /// <summary>Number of verified doctors with this specialty.</summary>
    public int DoctorCount { get; init; }
}
