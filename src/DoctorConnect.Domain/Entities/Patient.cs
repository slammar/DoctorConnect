using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Domain.Entities;

public class Patient : BaseEntity
{
    public Guid UserId { get; set; }
    public string? BloodType { get; set; }
    public string? Allergies { get; set; }
    public string? ChronicConditions { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string? InsuranceProvider { get; set; }
    public string? InsuranceNumber { get; set; }
    public Language PreferredLanguage { get; set; } = Language.French;
    public string? MedicalHistory { get; set; }

    // Navigation
    public User User { get; set; } = null!;
}
