namespace DoctorConnect.Domain.Entities;

/// <summary>
/// Immutable audit trail record — NOT a BaseEntity (no soft-delete, no audit fields on audit itself).
/// </summary>
public class AuditLog
{
    public Guid      Id            { get; set; } = Guid.NewGuid();
    public DateTime  Timestamp     { get; set; } = DateTime.UtcNow;
    public Guid?     UserId        { get; set; }
    public string?   UserEmail     { get; set; }
    public string?   UserRole      { get; set; }
    public string    Action        { get; set; } = null!;
    public string    EntityType    { get; set; } = null!;
    public string?   EntityId      { get; set; }
    public string?   OldValue      { get; set; }
    public string?   NewValue      { get; set; }
    public string?   IpAddress     { get; set; }
    public string?   UserAgent     { get; set; }
    public string?   CorrelationId { get; set; }
    public bool      IsSuccess     { get; set; } = true;
    public string?   ErrorMessage  { get; set; }
}
