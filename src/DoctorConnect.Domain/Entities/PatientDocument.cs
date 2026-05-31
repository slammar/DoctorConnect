using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Domain.Entities;

public class PatientDocument : BaseEntity
{
    public Guid PatientId { get; set; }
    public Guid? DoctorId { get; set; }
    public Guid? AppointmentId { get; set; }
    public DocumentType DocumentType { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string? Description { get; set; }

    // Navigation
    public User Patient { get; set; } = null!;
    public Doctor? Doctor { get; set; }
    public Appointment? Appointment { get; set; }
}
