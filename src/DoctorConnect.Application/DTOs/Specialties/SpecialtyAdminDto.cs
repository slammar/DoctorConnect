using System.ComponentModel.DataAnnotations;

namespace DoctorConnect.Application.DTOs.Specialties;

// ── Admin read ─────────────────────────────────────────────────────────────────

/// <summary>Full specialty record visible to admin (includes inactive and audit fields).</summary>
public class SpecialtyAdminDto
{
    public Guid Id { get; init; }

    /// <example>CARDIO</example>
    public string Code { get; init; } = string.Empty;

    /// <example>Cardiologie</example>
    public string NameFr { get; init; } = string.Empty;

    /// <example>أمراض القلب</example>
    public string NameAr { get; init; } = string.Empty;

    /// <example>/icons/specialties/cardiology.svg</example>
    public string? IconUrl { get; init; }

    public bool IsActive { get; init; }

    /// <summary>Position in UI dropdowns (ascending).</summary>
    public int DisplayOrder { get; init; }

    /// <summary>Number of doctors registered under this specialty.</summary>
    public int DoctorCount { get; init; }

    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
}

// ── Create ─────────────────────────────────────────────────────────────────────

public class CreateSpecialtyRequest
{
    /// <summary>
    /// Unique uppercase slug. Normalised to uppercase automatically.
    /// Allowed characters: A–Z, 0–9, underscore.
    /// </summary>
    /// <example>PNEUMO</example>
    [Required(ErrorMessage = "Le code est obligatoire.")]
    [MaxLength(30, ErrorMessage = "Le code ne peut pas dépasser 30 caractères.")]
    [RegularExpression(@"^[A-Z0-9_]+$",
        ErrorMessage = "Le code doit contenir uniquement des lettres majuscules, chiffres ou underscore.")]
    public string Code { get; set; } = string.Empty;

    /// <example>Pneumologie</example>
    [Required(ErrorMessage = "Le nom en français est obligatoire.")]
    [MaxLength(150, ErrorMessage = "Le nom français ne peut pas dépasser 150 caractères.")]
    public string NameFr { get; set; } = string.Empty;

    /// <example>أمراض الصدر والجهاز التنفسي</example>
    [Required(ErrorMessage = "Le nom en arabe est obligatoire.")]
    [MaxLength(150, ErrorMessage = "Le nom arabe ne peut pas dépasser 150 caractères.")]
    public string NameAr { get; set; } = string.Empty;

    /// <example>/icons/specialties/pulmonology.svg</example>
    [MaxLength(500, ErrorMessage = "L'URL de l'icône ne peut pas dépasser 500 caractères.")]
    public string? IconUrl { get; set; }

    /// <summary>Display order in dropdowns. Lower = earlier. Default: 99.</summary>
    /// <example>11</example>
    [Range(0, 9999, ErrorMessage = "L'ordre d'affichage doit être compris entre 0 et 9999.")]
    public int DisplayOrder { get; set; } = 99;
}

// ── Update ─────────────────────────────────────────────────────────────────────

/// <summary>
/// Fields that can be changed after creation.
/// All nullable — only non-null values are applied (PATCH semantics).
/// Note: <c>Code</c> is immutable after creation.
/// </summary>
public class UpdateSpecialtyRequest
{
    /// <example>Pneumologie &amp; Allergologie</example>
    [MaxLength(150, ErrorMessage = "Le nom français ne peut pas dépasser 150 caractères.")]
    public string? NameFr { get; set; }

    /// <example>أمراض الصدر والحساسية</example>
    [MaxLength(150, ErrorMessage = "Le nom arabe ne peut pas dépasser 150 caractères.")]
    public string? NameAr { get; set; }

    /// <example>/icons/specialties/pulmonology-v2.svg</example>
    [MaxLength(500, ErrorMessage = "L'URL de l'icône ne peut pas dépasser 500 caractères.")]
    public string? IconUrl { get; set; }

    [Range(0, 9999, ErrorMessage = "L'ordre d'affichage doit être compris entre 0 et 9999.")]
    public int? DisplayOrder { get; set; }

    public bool? IsActive { get; set; }
}
