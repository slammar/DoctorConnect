using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Domain.Entities;

/// <summary>
/// Represents a period during which the doctor is unavailable
/// (vacation, personal, emergency, etc.).
/// Checked at slot-generation time to mark slots as unavailable.
/// </summary>
public class BlockedTime : BaseEntity
{
    public Guid DoctorId { get; set; }

    /// <summary>Block start (UTC). May span multiple days (e.g., a week-long vacation).</summary>
    public DateTime StartUtc { get; set; }

    /// <summary>Block end (UTC, exclusive). Must be after StartUtc.</summary>
    public DateTime EndUtc { get; set; }

    /// <summary>Optional human-readable note (e.g., "Congrès médical", "Congé annuel").</summary>
    public string? Reason { get; set; }

    public BlockType Type { get; set; } = BlockType.Other;

    // Navigation
    public Doctor Doctor { get; set; } = null!;
}
