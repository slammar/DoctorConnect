namespace DoctorConnect.Domain.Entities;

/// <summary>
/// Medical specialty — multilingual (French + Arabic).
/// PK column: SpecialtyId (mapped via HasColumnName in configuration).
/// </summary>
public class Specialty : BaseEntity
{
    /// <summary>Slug code, e.g. "GENERAL", "CARDIO". Used for routing and icons.</summary>
    public string Code { get; set; } = string.Empty;

    public string NameFr { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;

    /// <summary>Relative or absolute URL to the specialty icon/SVG.</summary>
    public string? IconUrl { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Controls display order in UI dropdowns and search filters.</summary>
    public int DisplayOrder { get; set; }

    // Navigation
    public ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();
}
