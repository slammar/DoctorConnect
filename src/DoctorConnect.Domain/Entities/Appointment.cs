using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Domain.Entities;

/// <summary>
/// Medical appointment between a patient (User) and a doctor.
/// PK column: AppointmentId.
/// PatientId → Users (not the Patients profile table).
/// Status stored as INT for query performance.
/// </summary>
public class Appointment : BaseEntity
{
    /// <summary>FK → Users.UserId. The patient is a User with Role = Patient.</summary>
    public Guid PatientId { get; set; }

    /// <summary>FK → Doctors.DoctorId.</summary>
    public Guid DoctorId { get; set; }

    /// <summary>Calendar date of the appointment (DATE column — no time component).</summary>
    public DateOnly AppointmentDate { get; set; }

    /// <summary>Appointment start time (TIME column — no date component).</summary>
    public TimeOnly StartTime { get; set; }

    /// <summary>Appointment end time. Computed from StartTime + ConsultationDurationMinutes.</summary>
    public TimeOnly EndTime { get; set; }

    /// <summary>
    /// Status stored as INT for index efficiency and range queries.
    /// 0=Pending, 1=Confirmed, 2=Cancelled, 3=Completed, 4=NoShow, 5=Rescheduled
    /// </summary>
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    /// <summary>Patient-supplied reason for the visit (displayed to doctor).</summary>
    public string? ReasonForVisit { get; set; }

    /// <summary>Private doctor notes added post-consultation.</summary>
    public string? Notes { get; set; }

    public string? CancellationReason { get; set; }
    public bool IsFirstVisit { get; set; } = false;
    public bool IsVirtual { get; set; } = false;
    public string? MeetingLink { get; set; }
    public decimal? Fee { get; set; }
    public bool IsPaid { get; set; } = false;
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime? ReminderSentAt { get; set; }

    /// <summary>
    /// Optimistic concurrency token — prevents double-booking under concurrent requests.
    /// EF Core maps this to a SQL Server rowversion column automatically.
    /// </summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    // Navigation
    /// <summary>Patient navigation — User with Role = Patient.</summary>
    public User Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
}
