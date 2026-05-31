using System.ComponentModel.DataAnnotations;
using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Application.DTOs.Patients;

public class PatientProfileDto
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? PhoneNumber { get; init; }
    public Gender Gender { get; init; }
    public DateTime? DateOfBirth { get; init; }
    public string? Address { get; init; }
    public string? City { get; init; }
    public string? BloodType { get; init; }
    public string? Allergies { get; init; }
    public string? ChronicConditions { get; init; }
    public string? EmergencyContactName { get; init; }
    public string? EmergencyContactPhone { get; init; }
    public string? InsuranceProvider { get; init; }
    public string? InsuranceNumber { get; init; }
    public Language PreferredLanguage { get; init; }
    public string? ProfilePictureUrl { get; init; }
}

public class PatientDocumentDto
{
    public Guid Id { get; init; }
    public DocumentType DocumentType { get; init; }
    public string TypeLabel => DocumentType.ToString();
    public string FileName { get; init; } = string.Empty;
    public string FileUrl { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateTime CreatedAt { get; init; }
}

public class UpdatePatientProfileRequest
{
    [MaxLength(100)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(20)]
    public string? BloodType { get; set; }

    [MaxLength(1000)]
    public string? Allergies { get; set; }

    [MaxLength(1000)]
    public string? ChronicConditions { get; set; }

    [MaxLength(100)]
    public string? EmergencyContactName { get; set; }

    [MaxLength(30)]
    public string? EmergencyContactPhone { get; set; }

    [MaxLength(200)]
    public string? InsuranceProvider { get; set; }

    [MaxLength(100)]
    public string? InsuranceNumber { get; set; }

    public Language? PreferredLanguage { get; set; }
}

// ── Medical history ────────────────────────────────────────────────────────────

public class MedicationDto
{
    [MaxLength(200)] public string Name { get; set; } = string.Empty;
    [MaxLength(100)] public string? Dosage { get; set; }
    [MaxLength(100)] public string? Frequency { get; set; }
}

public class SurgeryDto
{
    [MaxLength(200)] public string Name { get; set; } = string.Empty;
    [MaxLength(50)]  public string? Date { get; set; }
    [MaxLength(200)] public string? Hospital { get; set; }
}

public class UpdateMedicalHistoryRequest
{
    public List<string>       ChronicConditions    { get; set; } = [];
    public List<string>       Allergies            { get; set; } = [];
    public List<MedicationDto> CurrentMedications  { get; set; } = [];
    public List<SurgeryDto>   PastSurgeries        { get; set; } = [];
    [MaxLength(2000)] public string? FamilyHistory { get; set; }
    [MaxLength(2000)] public string? Notes          { get; set; }
}

// ── Document upload request ────────────────────────────────────────────────────

public class UploadDocumentRequest
{
    [Required]
    public DocumentType DocumentType { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }
}

// ── Patient admin search ───────────────────────────────────────────────────────

public class PatientSearchResultDto
{
    public Guid    Id            { get; init; }
    public Guid    UserId        { get; init; }
    public string  FullName      { get; init; } = string.Empty;
    public string? Email         { get; init; }
    public string? PhoneNumber   { get; init; }
    public DateTime? DateOfBirth { get; init; }
    public string? City          { get; init; }
    public DateTime RegisteredAt { get; init; }
}
