namespace DoctorConnect.Domain.Entities;

public class Review : BaseEntity
{
    public Guid DoctorId { get; set; }
    public Guid PatientId { get; set; }
    public Guid AppointmentId { get; set; }

    /// <summary>Rating between 1 and 5.</summary>
    public int Rating { get; set; }
    public string? Comment { get; set; }

    /// <summary>True once admin has verified the review is genuine.</summary>
    public bool IsVerified { get; set; } = false;

    /// <summary>Flagged by a user as inappropriate.</summary>
    public bool IsReported { get; set; } = false;

    /// <summary>Note left by the admin when approving or rejecting.</summary>
    public string? ModerationNote { get; set; }

    // Navigation
    public Doctor Doctor { get; set; } = null!;
    public User Patient { get; set; } = null!;
    public Appointment Appointment { get; set; } = null!;
}
