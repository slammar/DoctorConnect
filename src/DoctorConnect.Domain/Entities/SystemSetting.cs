namespace DoctorConnect.Domain.Entities;

/// <summary>Key-value configuration store — NOT a BaseEntity.</summary>
public class SystemSetting
{
    public Guid     Id          { get; set; } = Guid.NewGuid();
    public string   Key         { get; set; } = null!;
    public string?  Value       { get; set; }
    public string   Category    { get; set; } = null!;
    public string   DataType    { get; set; } = null!;
    public string?  Description { get; set; }
    public DateTime UpdatedAt   { get; set; } = DateTime.UtcNow;
    public Guid?    UpdatedBy   { get; set; }
}
